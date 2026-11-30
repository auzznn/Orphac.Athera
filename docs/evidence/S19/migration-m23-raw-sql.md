# M23 ControlledManualJournals raw SQL

## Up migrationBuilder.Sql

```sql
                ALTER TABLE gl.journal_requests ENABLE ROW LEVEL SECURITY;
                ALTER TABLE gl.journal_requests FORCE ROW LEVEL SECURITY;
                ALTER TABLE gl.journal_request_lines ENABLE ROW LEVEL SECURITY;
                ALTER TABLE gl.journal_request_lines FORCE ROW LEVEL SECURITY;

                CREATE OR REPLACE FUNCTION gl.guard_journal_request_mutability()
                RETURNS trigger
                LANGUAGE plpgsql
                AS $$
                BEGIN
                    IF TG_OP = 'DELETE' THEN
                        RAISE EXCEPTION 'gl_journal_request_immutable: Journal requests cannot be deleted; cancel a pending request instead.'
                            USING ERRCODE = '55000';
                    END IF;

                    IF OLD.status <> 'PENDING' THEN
                        RAISE EXCEPTION 'gl_journal_request_decided_immutable: Decided or cancelled journal requests cannot be updated.'
                            USING ERRCODE = '55000';
                    END IF;

                    IF NEW.journal_request_id IS DISTINCT FROM OLD.journal_request_id
                       OR NEW.tenant_id IS DISTINCT FROM OLD.tenant_id
                       OR NEW.legal_entity_id IS DISTINCT FROM OLD.legal_entity_id
                       OR NEW.reference IS DISTINCT FROM OLD.reference
                       OR NEW.kind IS DISTINCT FROM OLD.kind
                       OR NEW.posting_date IS DISTINCT FROM OLD.posting_date
                       OR NEW.currency_code IS DISTINCT FROM OLD.currency_code
                       OR NEW.description IS DISTINCT FROM OLD.description
                       OR NEW.total_debit IS DISTINCT FROM OLD.total_debit
                       OR NEW.auto_reverse_on IS DISTINCT FROM OLD.auto_reverse_on
                       OR NEW.reversal_of_journal_id IS DISTINCT FROM OLD.reversal_of_journal_id
                       OR NEW.payload_hash IS DISTINCT FROM OLD.payload_hash
                       OR NEW.requested_by_user_id IS DISTINCT FROM OLD.requested_by_user_id
                       OR NEW.requested_at_utc IS DISTINCT FROM OLD.requested_at_utc THEN
                        RAISE EXCEPTION 'gl_journal_request_content_immutable: Journal request content cannot be edited; cancel and re-enter it instead.'
                            USING ERRCODE = '55000';
                    END IF;

                    RETURN NEW;
                END;
                $$;

                CREATE TRIGGER trg_guard_journal_request_mutability
                BEFORE UPDATE OR DELETE ON gl.journal_requests
                FOR EACH ROW
                EXECUTE FUNCTION gl.guard_journal_request_mutability();

                CREATE OR REPLACE FUNCTION gl.guard_journal_request_lines_immutability()
                RETURNS trigger
                LANGUAGE plpgsql
                AS $$
                BEGIN
                    RAISE EXCEPTION 'gl_journal_request_line_immutable: Journal request lines are insert-only and cannot be modified or deleted.'
                        USING ERRCODE = '55000';
                END;
                $$;

                CREATE TRIGGER trg_guard_journal_request_lines_immutability
                BEFORE UPDATE OR DELETE ON gl.journal_request_lines
                FOR EACH ROW
                EXECUTE FUNCTION gl.guard_journal_request_lines_immutability();

                CREATE OR REPLACE FUNCTION gl.enforce_journal_entry_integrity()
                RETURNS TRIGGER
                LANGUAGE plpgsql
                AS $$
                DECLARE
                  v_period_status text;
                  v_start_date date;
                  v_end_date date;
                  v_line_count integer;
                  v_sum_debit numeric(18,4);
                  v_sum_credit numeric(18,4);
                BEGIN
                  SELECT p.status, p.start_date, p.end_date
                  INTO v_period_status, v_start_date, v_end_date
                  FROM gl.financial_periods p
                  WHERE p.tenant_id = NEW.tenant_id
                    AND p.legal_entity_id = NEW.legal_entity_id
                    AND p.period_id = NEW.period_id;

                  IF NOT FOUND THEN
                    RAISE EXCEPTION 'gl_period_not_found: Financial period % missing for journal %.', NEW.period_id, NEW.journal_id;
                  END IF;

                  IF v_period_status <> 'OPEN' THEN
                    RAISE EXCEPTION 'gl_period_not_open: Cannot post journal % into % period %.', NEW.journal_id, v_period_status, NEW.period_id;
                  END IF;

                  IF NEW.posting_date < v_start_date OR NEW.posting_date > v_end_date THEN
                    RAISE EXCEPTION 'gl_posting_date_outside_period: Posting date % falls outside period %.', NEW.posting_date, NEW.period_id;
                  END IF;

                  SELECT COUNT(*)::integer,
                         COALESCE(SUM(l.debit_amount), 0::numeric(18,4)),
                         COALESCE(SUM(l.credit_amount), 0::numeric(18,4))
                  INTO v_line_count, v_sum_debit, v_sum_credit
                  FROM gl.journal_lines l
                  WHERE l.tenant_id = NEW.tenant_id
                    AND l.legal_entity_id = NEW.legal_entity_id
                    AND l.journal_id = NEW.journal_id;

                  IF v_line_count < 2 OR v_line_count <> NEW.line_count THEN
                    RAISE EXCEPTION 'gl_journal_line_count_mismatch: Journal % expected % lines, found %.', NEW.journal_id, NEW.line_count, v_line_count;
                  END IF;

                  IF v_sum_debit <= 0 OR v_sum_debit <> v_sum_credit OR v_sum_debit <> NEW.total_debit OR v_sum_credit <> NEW.total_credit THEN
                    RAISE EXCEPTION 'gl_journal_unbalanced: Journal % debit (%) credit (%) mismatch against header (% / %)', NEW.journal_id, v_sum_debit, v_sum_credit, NEW.total_debit, NEW.total_credit;
                  END IF;

                  IF NEW.source_module = 'GL_MANUAL' THEN
                    IF EXISTS (
                      SELECT 1
                      FROM gl.journal_lines l
                      JOIN gl.accounts a
                        ON a.tenant_id = l.tenant_id
                       AND a.legal_entity_id = l.legal_entity_id
                       AND a.account_id = l.account_id
                      WHERE l.tenant_id = NEW.tenant_id
                        AND l.legal_entity_id = NEW.legal_entity_id
                        AND l.journal_id = NEW.journal_id
                        AND (
                          a.is_control_account
                          OR EXISTS (
                            SELECT 1
                            FROM gl.account_mappings m
                            WHERE m.tenant_id = l.tenant_id
                              AND m.legal_entity_id = l.legal_entity_id
                              AND m.account_id = l.account_id
                              AND m.purpose_code IN ('INVENTORY_ASSET', 'GRNI_CLEARING', 'AP_TRADE_CONTROL', 'AR_TRADE_CONTROL', 'BANK_OUTBOUND_CLEARING')
                          )
                        )
                    ) THEN
                      RAISE EXCEPTION 'control_account_manual_posting_blocked: Manual journal % touches a subledger control account.', NEW.journal_id;
                    END IF;

                    IF NOT EXISTS (
                      SELECT 1
                      FROM gl.journal_requests r
                      WHERE r.tenant_id = NEW.tenant_id
                        AND r.legal_entity_id = NEW.legal_entity_id
                        AND r.posted_journal_id = NEW.journal_id
                        AND r.status = 'APPROVED'
                        AND r.decided_by_user_id IS NOT NULL
                        AND r.decided_by_user_id <> r.requested_by_user_id
                    ) THEN
                      RAISE EXCEPTION 'gl_manual_journal_request_required: Manual journal % requires an approved four-eyes journal request.', NEW.journal_id;
                    END IF;
                  END IF;

                  RETURN NULL;
                END;
                $$;

                DO $$
                BEGIN
                  IF EXISTS (SELECT 1 FROM pg_roles WHERE rolname = 'athera_app') THEN
                    GRANT SELECT, INSERT, UPDATE ON TABLE gl.journal_requests TO athera_app;
                    GRANT SELECT, INSERT ON TABLE gl.journal_request_lines TO athera_app;

                    CREATE POLICY p_gl_journal_requests_select ON gl.journal_requests FOR SELECT TO athera_app USING (tenant_id = platform.current_tenant_id());
                    CREATE POLICY p_gl_journal_requests_insert ON gl.journal_requests FOR INSERT TO athera_app WITH CHECK (tenant_id = platform.current_tenant_id());
                    CREATE POLICY p_gl_journal_requests_update ON gl.journal_requests FOR UPDATE TO athera_app USING (tenant_id = platform.current_tenant_id()) WITH CHECK (tenant_id = platform.current_tenant_id());

                    CREATE POLICY p_gl_journal_request_lines_select ON gl.journal_request_lines FOR SELECT TO athera_app USING (tenant_id = platform.current_tenant_id());
                    CREATE POLICY p_gl_journal_request_lines_insert ON gl.journal_request_lines FOR INSERT TO athera_app WITH CHECK (tenant_id = platform.current_tenant_id());
                  END IF;

                  IF EXISTS (SELECT 1 FROM pg_roles WHERE rolname = 'athera_migrator') THEN
                    CREATE POLICY p_gl_journal_requests_migrator_all ON gl.journal_requests FOR ALL TO athera_migrator USING (true) WITH CHECK (true);
                    CREATE POLICY p_gl_journal_request_lines_migrator_all ON gl.journal_request_lines FOR ALL TO athera_migrator USING (true) WITH CHECK (true);
                  END IF;
                END $$;
```

## Down migrationBuilder.Sql

```sql
                DROP TRIGGER IF EXISTS trg_guard_journal_request_mutability ON gl.journal_requests;
                DROP FUNCTION IF EXISTS gl.guard_journal_request_mutability();
                DROP TRIGGER IF EXISTS trg_guard_journal_request_lines_immutability ON gl.journal_request_lines;
                DROP FUNCTION IF EXISTS gl.guard_journal_request_lines_immutability();

                CREATE OR REPLACE FUNCTION gl.enforce_journal_entry_integrity()
                RETURNS TRIGGER
                LANGUAGE plpgsql
                AS $$
                DECLARE
                  v_period_status text;
                  v_start_date date;
                  v_end_date date;
                  v_line_count integer;
                  v_sum_debit numeric(18,4);
                  v_sum_credit numeric(18,4);
                BEGIN
                  SELECT p.status, p.start_date, p.end_date
                  INTO v_period_status, v_start_date, v_end_date
                  FROM gl.financial_periods p
                  WHERE p.tenant_id = NEW.tenant_id
                    AND p.legal_entity_id = NEW.legal_entity_id
                    AND p.period_id = NEW.period_id;

                  IF NOT FOUND THEN
                    RAISE EXCEPTION 'gl_period_not_found: Financial period % missing for journal %.', NEW.period_id, NEW.journal_id;
                  END IF;

                  IF v_period_status <> 'OPEN' THEN
                    RAISE EXCEPTION 'gl_period_not_open: Cannot post journal % into % period %.', NEW.journal_id, v_period_status, NEW.period_id;
                  END IF;

                  IF NEW.posting_date < v_start_date OR NEW.posting_date > v_end_date THEN
                    RAISE EXCEPTION 'gl_posting_date_outside_period: Posting date % falls outside period %.', NEW.posting_date, NEW.period_id;
                  END IF;

                  SELECT COUNT(*)::integer,
                         COALESCE(SUM(l.debit_amount), 0::numeric(18,4)),
                         COALESCE(SUM(l.credit_amount), 0::numeric(18,4))
                  INTO v_line_count, v_sum_debit, v_sum_credit
                  FROM gl.journal_lines l
                  WHERE l.tenant_id = NEW.tenant_id
                    AND l.legal_entity_id = NEW.legal_entity_id
                    AND l.journal_id = NEW.journal_id;

                  IF v_line_count < 2 OR v_line_count <> NEW.line_count THEN
                    RAISE EXCEPTION 'gl_journal_line_count_mismatch: Journal % expected % lines, found %.', NEW.journal_id, NEW.line_count, v_line_count;
                  END IF;

                  IF v_sum_debit <= 0 OR v_sum_debit <> v_sum_credit OR v_sum_debit <> NEW.total_debit OR v_sum_credit <> NEW.total_credit THEN
                    RAISE EXCEPTION 'gl_journal_unbalanced: Journal % debit (%) credit (%) mismatch against header (% / %)', NEW.journal_id, v_sum_debit, v_sum_credit, NEW.total_debit, NEW.total_credit;
                  END IF;

                  RETURN NULL;
                END;
                $$;
```
