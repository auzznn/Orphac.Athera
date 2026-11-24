# M19 verification and UAT

Tested with ASP.NET Core 10.0.12, Chromium and an isolated PostgreSQL 18 instance. The API used the non-owner `athera_app` role. No deployment or migration of the developer's database. Product Owner acceptance pending.

## Verification

Source base: `082408e`, with the preceding local security hardening. The implementation commit is the commit introducing this evidence file (`git log --diff-filter=A --format=%H -- docs/evidence/M19/README.md`). See [recorded check output](checks.log). The solution run passed all 79 unit tests and 130 of 132 integration tests on the first pass. The two fixture connection timeouts passed on isolated retry; this was not a single all-green full run.

- M19 storage and auth flow tests: real cookie issuance, TOTP login/lockout, challenge expiry and replay, five-minute session-local elevation, immediate revocation, protected tokens, append-only audit and actor RLS. The focused storage rerun additionally checks the validated `sid`, trusted-vs-untrusted forwarded IPs and one audit row per actual context change.
- Migration rehearsal: M19 refused preexisting plaintext tokens. `--protect-identity-tokens` preserved the original secret, then converted zero rows on a second run. M19 subsequently applied. Legacy Identity password hashes upgraded during a successful login.
- Procurement and Sales tests set `RequiresApproverMfa` on a real approval policy, keep the account enrolled, remove MFA evidence from the active session, then submit the same decision before and after genuine TOTP step-up.
- Chromium with a virtual CTAP2 authenticator performed registration, signed an assertion on a fresh session, and verified that replay failed. No physical authenticator or production ingress was tested.
- Browser runs also exercised login/logout, desktop and mobile layout, independent approval, member revocation and payment release. The latter two required explicit reauthentication and a manual retry.
- The default Next.js production build (Turbopack), generated OpenAPI/TypeScript check and TypeScript check passed. An optional webpack build reported the pre-existing named `InventorySheet` export in the inventory route.

## Rehearsal

1. Use a disposable PostgreSQL instance. Configure an encrypted Data Protection ring and `Security:Passkeys:Origin` following the [operations runbook](../../runbooks/LOCAL_AND_STAGING_OPERATIONS_RUNBOOK.md#7-data-protection-key-ring-m19). For existing data, quiesce writers, back up, run the token conversion, then migrate.
2. Sign in with separate cookie jars. Attempt bank-account, member or grant changes. Expect `403 step_up_required`, and verify no mutation occurred. Step up one jar only; retry explicitly. The other jar must remain unelevated. Repeat after five minutes.
3. Enroll TOTP, verify once, then sign in from a fresh jar. Password alone must return `401 mfa_challenge_required`; `/api/auth/me` must remain unauthorized. Complete the challenge and confirm the server row records both `pwd` and `mfa`.
4. Register a passkey after step-up. From another authenticated session, request assertion options, complete the normal browser ceremony and confirm fresh elevation. Reusing that completed assertion must fail.
5. Revoke one session, then use its existing cookie. The next protected request must return `401`. Verify that neither a sibling session nor another user's account history becomes readable.

Use synthetic identities only. Do not publish cookies, passwords, TOTP material, private keys or raw authentication traces as evidence.
