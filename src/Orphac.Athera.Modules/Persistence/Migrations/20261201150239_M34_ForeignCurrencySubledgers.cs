using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Orphac.Athera.Modules.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class M34_ForeignCurrencySubledgers : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "ck_valued_acceptances_currency",
                schema: "procurement",
                table: "valued_acceptances");

            migrationBuilder.DropCheckConstraint(
                name: "ck_valuation_pools_currency",
                schema: "inventory",
                table: "valuation_pools");

            migrationBuilder.DropCheckConstraint(
                name: "ck_valuation_entries_currency",
                schema: "inventory",
                table: "valuation_entries");

            migrationBuilder.DropCheckConstraint(
                name: "ck_supplier_returns_currency",
                schema: "procurement",
                table: "supplier_returns");

            migrationBuilder.DropCheckConstraint(
                name: "ck_supplier_payments_currency",
                schema: "ap",
                table: "supplier_payments");

            migrationBuilder.DropCheckConstraint(
                name: "ck_supplier_payments_method",
                schema: "ap",
                table: "supplier_payments");

            migrationBuilder.DropCheckConstraint(
                name: "ck_supplier_credits_currency",
                schema: "ap",
                table: "supplier_credits");

            migrationBuilder.DropCheckConstraint(
                name: "ck_supplier_bills_currency",
                schema: "ap",
                table: "supplier_bills");

            migrationBuilder.DropCheckConstraint(
                name: "ck_shipments_currency",
                schema: "fulfillment",
                table: "shipments");

            migrationBuilder.DropCheckConstraint(
                name: "ck_receipt_accruals_currency",
                schema: "gl",
                table: "receipt_accruals");

            migrationBuilder.DropCheckConstraint(
                name: "ck_payment_instructions_currency",
                schema: "cash",
                table: "payment_instructions");

            migrationBuilder.DropCheckConstraint(
                name: "ck_payable_items_currency",
                schema: "ap",
                table: "payable_items");

            migrationBuilder.DropCheckConstraint(
                name: "ck_inv_price_adj_currency",
                schema: "inventory",
                table: "invoice_price_adjustments");

            migrationBuilder.DropCheckConstraint(
                name: "ck_bank_statements_currency",
                schema: "cash",
                table: "bank_statements");

            migrationBuilder.DropCheckConstraint(
                name: "ck_bank_accounts_currency",
                schema: "cash",
                table: "bank_accounts");

            migrationBuilder.AddColumn<decimal>(
                name: "exchange_rate",
                schema: "procurement",
                table: "valued_acceptances",
                type: "numeric(18,8)",
                nullable: false,
                defaultValue: 1m);

            migrationBuilder.AddColumn<string>(
                name: "transaction_currency_code",
                schema: "procurement",
                table: "valued_acceptances",
                type: "character varying(3)",
                maxLength: 3,
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "transaction_total_amount",
                schema: "procurement",
                table: "valued_acceptances",
                type: "numeric(18,4)",
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "exchange_rate",
                schema: "ap",
                table: "supplier_payments",
                type: "numeric(18,8)",
                nullable: false,
                defaultValue: 1m);

            migrationBuilder.AddColumn<decimal>(
                name: "functional_reconciled_amount",
                schema: "ap",
                table: "supplier_payments",
                type: "numeric(18,4)",
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<decimal>(
                name: "functional_remaining_clearing_amount",
                schema: "ap",
                table: "supplier_payments",
                type: "numeric(18,4)",
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<decimal>(
                name: "functional_total_allocated_amount",
                schema: "ap",
                table: "supplier_payments",
                type: "numeric(18,4)",
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<decimal>(
                name: "realized_fx_amount",
                schema: "ap",
                table: "supplier_payments",
                type: "numeric(18,4)",
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<decimal>(
                name: "exchange_rate",
                schema: "ap",
                table: "supplier_bills",
                type: "numeric(18,8)",
                nullable: false,
                defaultValue: 1m);

            migrationBuilder.AddColumn<decimal>(
                name: "functional_net_payable_amount",
                schema: "ap",
                table: "supplier_bills",
                type: "numeric(18,4)",
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<decimal>(
                name: "tax_exchange_rate",
                schema: "ap",
                table: "supplier_bills",
                type: "numeric(18,8)",
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "functional_allocated_amount",
                schema: "ar",
                table: "receipt_allocations",
                type: "numeric(18,2)",
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<decimal>(
                name: "realized_fx_amount",
                schema: "ar",
                table: "receipt_allocations",
                type: "numeric(18,2)",
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<Guid>(
                name: "reversal_fx_journal_id",
                schema: "ar",
                table: "receipt_allocations",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "settlement_fx_journal_id",
                schema: "ar",
                table: "receipt_allocations",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "exchange_rate",
                schema: "gl",
                table: "receipt_accruals",
                type: "numeric(18,8)",
                nullable: false,
                defaultValue: 1m);

            migrationBuilder.AddColumn<decimal>(
                name: "transaction_accrued_amount",
                schema: "gl",
                table: "receipt_accruals",
                type: "numeric(18,4)",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "transaction_currency_code",
                schema: "gl",
                table: "receipt_accruals",
                type: "character varying(3)",
                maxLength: 3,
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "functional_allocated_amount",
                schema: "ap",
                table: "payment_allocations",
                type: "numeric(18,4)",
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<decimal>(
                name: "realized_fx_amount",
                schema: "ap",
                table: "payment_allocations",
                type: "numeric(18,4)",
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<decimal>(
                name: "exchange_rate",
                schema: "ap",
                table: "payable_items",
                type: "numeric(18,8)",
                nullable: false,
                defaultValue: 1m);

            migrationBuilder.AddColumn<decimal>(
                name: "functional_credited_amount",
                schema: "ap",
                table: "payable_items",
                type: "numeric(18,4)",
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<decimal>(
                name: "functional_net_payable_amount",
                schema: "ap",
                table: "payable_items",
                type: "numeric(18,4)",
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<decimal>(
                name: "functional_paid_amount",
                schema: "ap",
                table: "payable_items",
                type: "numeric(18,4)",
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<decimal>(
                name: "functional_remaining_open_amount",
                schema: "ap",
                table: "payable_items",
                type: "numeric(18,4)",
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<decimal>(
                name: "exchange_rate",
                schema: "ar",
                table: "customer_receivables",
                type: "numeric(18,8)",
                nullable: false,
                defaultValue: 1m);

            migrationBuilder.AddColumn<decimal>(
                name: "functional_credited_amount",
                schema: "ar",
                table: "customer_receivables",
                type: "numeric(18,2)",
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<decimal>(
                name: "functional_open_amount",
                schema: "ar",
                table: "customer_receivables",
                type: "numeric(18,2)",
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<decimal>(
                name: "functional_original_amount",
                schema: "ar",
                table: "customer_receivables",
                type: "numeric(18,2)",
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<decimal>(
                name: "functional_received_amount",
                schema: "ar",
                table: "customer_receivables",
                type: "numeric(18,2)",
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<decimal>(
                name: "exchange_rate",
                schema: "ar",
                table: "customer_receipts",
                type: "numeric(18,8)",
                nullable: false,
                defaultValue: 1m);

            migrationBuilder.AddColumn<decimal>(
                name: "functional_allocated_amount",
                schema: "ar",
                table: "customer_receipts",
                type: "numeric(18,2)",
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<decimal>(
                name: "functional_receipt_amount",
                schema: "ar",
                table: "customer_receipts",
                type: "numeric(18,2)",
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<decimal>(
                name: "functional_unapplied_amount",
                schema: "ar",
                table: "customer_receipts",
                type: "numeric(18,2)",
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<decimal>(
                name: "exchange_rate",
                schema: "billing",
                table: "customer_invoices",
                type: "numeric(18,8)",
                nullable: false,
                defaultValue: 1m);

            migrationBuilder.AddColumn<decimal>(
                name: "functional_grand_total_amount",
                schema: "billing",
                table: "customer_invoices",
                type: "numeric(18,2)",
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<decimal>(
                name: "functional_subtotal_amount",
                schema: "billing",
                table: "customer_invoices",
                type: "numeric(18,2)",
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<decimal>(
                name: "functional_tax_amount",
                schema: "billing",
                table: "customer_invoices",
                type: "numeric(18,2)",
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<decimal>(
                name: "tax_exchange_rate",
                schema: "billing",
                table: "customer_invoices",
                type: "numeric(18,8)",
                nullable: true);

            migrationBuilder.AddCheckConstraint(
                name: "ck_valued_acceptances_currency",
                schema: "procurement",
                table: "valued_acceptances",
                sql: "currency_code ~ '^[A-Z]{3}$'");

            migrationBuilder.AddCheckConstraint(
                name: "ck_valuation_pools_currency",
                schema: "inventory",
                table: "valuation_pools",
                sql: "currency_code ~ '^[A-Z]{3}$'");

            migrationBuilder.AddCheckConstraint(
                name: "ck_valuation_entries_currency",
                schema: "inventory",
                table: "valuation_entries",
                sql: "currency_code ~ '^[A-Z]{3}$'");

            migrationBuilder.AddCheckConstraint(
                name: "ck_supplier_returns_currency",
                schema: "procurement",
                table: "supplier_returns",
                sql: "currency_code ~ '^[A-Z]{3}$'");

            migrationBuilder.AddCheckConstraint(
                name: "ck_supplier_payments_currency",
                schema: "ap",
                table: "supplier_payments",
                sql: "currency_code ~ '^[A-Z]{3}$'");

            migrationBuilder.AddCheckConstraint(
                name: "ck_supplier_payments_method",
                schema: "ap",
                table: "supplier_payments",
                sql: "payment_method IN ('BANK_TRANSFER_IDR', 'CLEARING_RTGS', 'BIFAST_IDR', 'WIRE_SWIFT_FX')");

            migrationBuilder.AddCheckConstraint(
                name: "ck_supplier_credits_currency",
                schema: "ap",
                table: "supplier_credits",
                sql: "currency_code ~ '^[A-Z]{3}$'");

            migrationBuilder.AddCheckConstraint(
                name: "ck_supplier_bills_currency",
                schema: "ap",
                table: "supplier_bills",
                sql: "currency_code ~ '^[A-Z]{3}$'");

            migrationBuilder.AddCheckConstraint(
                name: "ck_shipments_currency",
                schema: "fulfillment",
                table: "shipments",
                sql: "currency_code ~ '^[A-Z]{3}$'");

            migrationBuilder.AddCheckConstraint(
                name: "ck_receipt_accruals_currency",
                schema: "gl",
                table: "receipt_accruals",
                sql: "currency_code ~ '^[A-Z]{3}$'");

            migrationBuilder.AddCheckConstraint(
                name: "ck_payment_instructions_currency",
                schema: "cash",
                table: "payment_instructions",
                sql: "currency_code ~ '^[A-Z]{3}$'");

            migrationBuilder.AddCheckConstraint(
                name: "ck_payable_items_currency",
                schema: "ap",
                table: "payable_items",
                sql: "currency_code ~ '^[A-Z]{3}$'");

            migrationBuilder.AddCheckConstraint(
                name: "ck_inv_price_adj_currency",
                schema: "inventory",
                table: "invoice_price_adjustments",
                sql: "currency_code ~ '^[A-Z]{3}$'");

            migrationBuilder.AddCheckConstraint(
                name: "ck_bank_statements_currency",
                schema: "cash",
                table: "bank_statements",
                sql: "currency_code ~ '^[A-Z]{3}$'");

            migrationBuilder.AddCheckConstraint(
                name: "ck_bank_accounts_currency",
                schema: "cash",
                table: "bank_accounts",
                sql: "currency_code ~ '^[A-Z]{3}$'");

            migrationBuilder.Sql("""
                ALTER TABLE procurement.valued_acceptances DISABLE TRIGGER USER;
                UPDATE procurement.valued_acceptances
                SET transaction_currency_code = currency_code, transaction_total_amount = total_accepted_amount
                WHERE transaction_currency_code IS NULL;
                ALTER TABLE procurement.valued_acceptances ENABLE TRIGGER USER;

                ALTER TABLE gl.receipt_accruals DISABLE TRIGGER USER;
                UPDATE gl.receipt_accruals
                SET transaction_currency_code = currency_code, transaction_accrued_amount = accrued_amount
                WHERE transaction_currency_code IS NULL;
                ALTER TABLE gl.receipt_accruals ENABLE TRIGGER USER;

                ALTER TABLE ap.supplier_bills DISABLE TRIGGER USER;
                UPDATE ap.supplier_bills
                SET functional_net_payable_amount = net_payable_amount
                WHERE functional_net_payable_amount = 0 AND net_payable_amount <> 0;
                ALTER TABLE ap.supplier_bills ENABLE TRIGGER USER;

                UPDATE ap.payable_items
                SET functional_net_payable_amount = net_payable_amount,
                    functional_paid_amount = paid_amount,
                    functional_credited_amount = credited_amount,
                    functional_remaining_open_amount = remaining_open_amount
                WHERE functional_net_payable_amount = 0 AND net_payable_amount <> 0;

                ALTER TABLE ap.supplier_payments DISABLE TRIGGER USER;
                UPDATE ap.supplier_payments
                SET functional_total_allocated_amount = total_allocated_amount,
                    functional_reconciled_amount = reconciled_amount,
                    functional_remaining_clearing_amount = remaining_clearing_amount
                WHERE functional_total_allocated_amount = 0 AND total_allocated_amount <> 0;
                ALTER TABLE ap.supplier_payments ENABLE TRIGGER USER;

                ALTER TABLE ap.payment_allocations DISABLE TRIGGER USER;
                UPDATE ap.payment_allocations
                SET functional_allocated_amount = allocated_amount
                WHERE functional_allocated_amount = 0 AND allocated_amount <> 0;
                ALTER TABLE ap.payment_allocations ENABLE TRIGGER USER;

                ALTER TABLE billing.customer_invoices DISABLE TRIGGER USER;
                UPDATE billing.customer_invoices
                SET functional_subtotal_amount = subtotal_amount,
                    functional_tax_amount = tax_amount,
                    functional_grand_total_amount = grand_total_amount
                WHERE functional_grand_total_amount = 0 AND grand_total_amount <> 0;
                ALTER TABLE billing.customer_invoices ENABLE TRIGGER USER;

                UPDATE ar.customer_receivables
                SET functional_original_amount = original_amount,
                    functional_credited_amount = credited_amount,
                    functional_received_amount = received_amount,
                    functional_open_amount = open_amount
                WHERE functional_original_amount = 0 AND original_amount <> 0;

                ALTER TABLE ar.customer_receipts DISABLE TRIGGER USER;
                UPDATE ar.customer_receipts
                SET functional_receipt_amount = receipt_amount,
                    functional_allocated_amount = allocated_amount,
                    functional_unapplied_amount = unapplied_amount
                WHERE functional_receipt_amount = 0 AND receipt_amount <> 0;
                ALTER TABLE ar.customer_receipts ENABLE TRIGGER USER;

                UPDATE ar.receipt_allocations
                SET functional_allocated_amount = allocated_amount
                WHERE functional_allocated_amount = 0 AND allocated_amount <> 0;
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "ck_valued_acceptances_currency",
                schema: "procurement",
                table: "valued_acceptances");

            migrationBuilder.DropCheckConstraint(
                name: "ck_valuation_pools_currency",
                schema: "inventory",
                table: "valuation_pools");

            migrationBuilder.DropCheckConstraint(
                name: "ck_valuation_entries_currency",
                schema: "inventory",
                table: "valuation_entries");

            migrationBuilder.DropCheckConstraint(
                name: "ck_supplier_returns_currency",
                schema: "procurement",
                table: "supplier_returns");

            migrationBuilder.DropCheckConstraint(
                name: "ck_supplier_payments_currency",
                schema: "ap",
                table: "supplier_payments");

            migrationBuilder.DropCheckConstraint(
                name: "ck_supplier_payments_method",
                schema: "ap",
                table: "supplier_payments");

            migrationBuilder.DropCheckConstraint(
                name: "ck_supplier_credits_currency",
                schema: "ap",
                table: "supplier_credits");

            migrationBuilder.DropCheckConstraint(
                name: "ck_supplier_bills_currency",
                schema: "ap",
                table: "supplier_bills");

            migrationBuilder.DropCheckConstraint(
                name: "ck_shipments_currency",
                schema: "fulfillment",
                table: "shipments");

            migrationBuilder.DropCheckConstraint(
                name: "ck_receipt_accruals_currency",
                schema: "gl",
                table: "receipt_accruals");

            migrationBuilder.DropCheckConstraint(
                name: "ck_payment_instructions_currency",
                schema: "cash",
                table: "payment_instructions");

            migrationBuilder.DropCheckConstraint(
                name: "ck_payable_items_currency",
                schema: "ap",
                table: "payable_items");

            migrationBuilder.DropCheckConstraint(
                name: "ck_inv_price_adj_currency",
                schema: "inventory",
                table: "invoice_price_adjustments");

            migrationBuilder.DropCheckConstraint(
                name: "ck_bank_statements_currency",
                schema: "cash",
                table: "bank_statements");

            migrationBuilder.DropCheckConstraint(
                name: "ck_bank_accounts_currency",
                schema: "cash",
                table: "bank_accounts");

            migrationBuilder.DropColumn(
                name: "exchange_rate",
                schema: "procurement",
                table: "valued_acceptances");

            migrationBuilder.DropColumn(
                name: "transaction_currency_code",
                schema: "procurement",
                table: "valued_acceptances");

            migrationBuilder.DropColumn(
                name: "transaction_total_amount",
                schema: "procurement",
                table: "valued_acceptances");

            migrationBuilder.DropColumn(
                name: "exchange_rate",
                schema: "ap",
                table: "supplier_payments");

            migrationBuilder.DropColumn(
                name: "functional_reconciled_amount",
                schema: "ap",
                table: "supplier_payments");

            migrationBuilder.DropColumn(
                name: "functional_remaining_clearing_amount",
                schema: "ap",
                table: "supplier_payments");

            migrationBuilder.DropColumn(
                name: "functional_total_allocated_amount",
                schema: "ap",
                table: "supplier_payments");

            migrationBuilder.DropColumn(
                name: "realized_fx_amount",
                schema: "ap",
                table: "supplier_payments");

            migrationBuilder.DropColumn(
                name: "exchange_rate",
                schema: "ap",
                table: "supplier_bills");

            migrationBuilder.DropColumn(
                name: "functional_net_payable_amount",
                schema: "ap",
                table: "supplier_bills");

            migrationBuilder.DropColumn(
                name: "tax_exchange_rate",
                schema: "ap",
                table: "supplier_bills");

            migrationBuilder.DropColumn(
                name: "functional_allocated_amount",
                schema: "ar",
                table: "receipt_allocations");

            migrationBuilder.DropColumn(
                name: "realized_fx_amount",
                schema: "ar",
                table: "receipt_allocations");

            migrationBuilder.DropColumn(
                name: "reversal_fx_journal_id",
                schema: "ar",
                table: "receipt_allocations");

            migrationBuilder.DropColumn(
                name: "settlement_fx_journal_id",
                schema: "ar",
                table: "receipt_allocations");

            migrationBuilder.DropColumn(
                name: "exchange_rate",
                schema: "gl",
                table: "receipt_accruals");

            migrationBuilder.DropColumn(
                name: "transaction_accrued_amount",
                schema: "gl",
                table: "receipt_accruals");

            migrationBuilder.DropColumn(
                name: "transaction_currency_code",
                schema: "gl",
                table: "receipt_accruals");

            migrationBuilder.DropColumn(
                name: "functional_allocated_amount",
                schema: "ap",
                table: "payment_allocations");

            migrationBuilder.DropColumn(
                name: "realized_fx_amount",
                schema: "ap",
                table: "payment_allocations");

            migrationBuilder.DropColumn(
                name: "exchange_rate",
                schema: "ap",
                table: "payable_items");

            migrationBuilder.DropColumn(
                name: "functional_credited_amount",
                schema: "ap",
                table: "payable_items");

            migrationBuilder.DropColumn(
                name: "functional_net_payable_amount",
                schema: "ap",
                table: "payable_items");

            migrationBuilder.DropColumn(
                name: "functional_paid_amount",
                schema: "ap",
                table: "payable_items");

            migrationBuilder.DropColumn(
                name: "functional_remaining_open_amount",
                schema: "ap",
                table: "payable_items");

            migrationBuilder.DropColumn(
                name: "exchange_rate",
                schema: "ar",
                table: "customer_receivables");

            migrationBuilder.DropColumn(
                name: "functional_credited_amount",
                schema: "ar",
                table: "customer_receivables");

            migrationBuilder.DropColumn(
                name: "functional_open_amount",
                schema: "ar",
                table: "customer_receivables");

            migrationBuilder.DropColumn(
                name: "functional_original_amount",
                schema: "ar",
                table: "customer_receivables");

            migrationBuilder.DropColumn(
                name: "functional_received_amount",
                schema: "ar",
                table: "customer_receivables");

            migrationBuilder.DropColumn(
                name: "exchange_rate",
                schema: "ar",
                table: "customer_receipts");

            migrationBuilder.DropColumn(
                name: "functional_allocated_amount",
                schema: "ar",
                table: "customer_receipts");

            migrationBuilder.DropColumn(
                name: "functional_receipt_amount",
                schema: "ar",
                table: "customer_receipts");

            migrationBuilder.DropColumn(
                name: "functional_unapplied_amount",
                schema: "ar",
                table: "customer_receipts");

            migrationBuilder.DropColumn(
                name: "exchange_rate",
                schema: "billing",
                table: "customer_invoices");

            migrationBuilder.DropColumn(
                name: "functional_grand_total_amount",
                schema: "billing",
                table: "customer_invoices");

            migrationBuilder.DropColumn(
                name: "functional_subtotal_amount",
                schema: "billing",
                table: "customer_invoices");

            migrationBuilder.DropColumn(
                name: "functional_tax_amount",
                schema: "billing",
                table: "customer_invoices");

            migrationBuilder.DropColumn(
                name: "tax_exchange_rate",
                schema: "billing",
                table: "customer_invoices");

            migrationBuilder.AddCheckConstraint(
                name: "ck_valued_acceptances_currency",
                schema: "procurement",
                table: "valued_acceptances",
                sql: "currency_code = 'IDR'");

            migrationBuilder.AddCheckConstraint(
                name: "ck_valuation_pools_currency",
                schema: "inventory",
                table: "valuation_pools",
                sql: "currency_code = 'IDR'");

            migrationBuilder.AddCheckConstraint(
                name: "ck_valuation_entries_currency",
                schema: "inventory",
                table: "valuation_entries",
                sql: "currency_code = 'IDR'");

            migrationBuilder.AddCheckConstraint(
                name: "ck_supplier_returns_currency",
                schema: "procurement",
                table: "supplier_returns",
                sql: "currency_code = 'IDR'");

            migrationBuilder.AddCheckConstraint(
                name: "ck_supplier_payments_currency",
                schema: "ap",
                table: "supplier_payments",
                sql: "currency_code = 'IDR'");

            migrationBuilder.AddCheckConstraint(
                name: "ck_supplier_payments_method",
                schema: "ap",
                table: "supplier_payments",
                sql: "payment_method IN ('BANK_TRANSFER_IDR', 'CLEARING_RTGS', 'BIFAST_IDR')");

            migrationBuilder.AddCheckConstraint(
                name: "ck_supplier_credits_currency",
                schema: "ap",
                table: "supplier_credits",
                sql: "currency_code = 'IDR'");

            migrationBuilder.AddCheckConstraint(
                name: "ck_supplier_bills_currency",
                schema: "ap",
                table: "supplier_bills",
                sql: "currency_code = 'IDR'");

            migrationBuilder.AddCheckConstraint(
                name: "ck_shipments_currency",
                schema: "fulfillment",
                table: "shipments",
                sql: "currency_code = 'IDR'");

            migrationBuilder.AddCheckConstraint(
                name: "ck_receipt_accruals_currency",
                schema: "gl",
                table: "receipt_accruals",
                sql: "currency_code = 'IDR'");

            migrationBuilder.AddCheckConstraint(
                name: "ck_payment_instructions_currency",
                schema: "cash",
                table: "payment_instructions",
                sql: "currency_code = 'IDR'");

            migrationBuilder.AddCheckConstraint(
                name: "ck_payable_items_currency",
                schema: "ap",
                table: "payable_items",
                sql: "currency_code = 'IDR'");

            migrationBuilder.AddCheckConstraint(
                name: "ck_inv_price_adj_currency",
                schema: "inventory",
                table: "invoice_price_adjustments",
                sql: "currency_code = 'IDR'");

            migrationBuilder.AddCheckConstraint(
                name: "ck_bank_statements_currency",
                schema: "cash",
                table: "bank_statements",
                sql: "currency_code = 'IDR'");

            migrationBuilder.AddCheckConstraint(
                name: "ck_bank_accounts_currency",
                schema: "cash",
                table: "bank_accounts",
                sql: "currency_code = 'IDR'");
        }
    }
}
