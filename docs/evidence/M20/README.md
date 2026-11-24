# M20 account settings: verification and UAT

Source base: `cb6f4a3`. This slice extends the M19 database rather than replacing or recreating its credential tables. No production deployment or owner acceptance.

## Local results

- PostgreSQL 18: 23/23 focused HTTP integration tests passed with the application role (15 account settings, eight M19 auth flows). Includes the boundary where the old inbox veto must outlive the initial confirmation deadline. See [integration log](integration.log).
- Web: 66/66 Vitest tests; typecheck and lint passed. The default Next.js 16.4.6 Turbopack production build passed in an isolated copy. See [web log](web.log).
- Chromium: both M20 scenarios passed on a disposable stack. Registered a virtual passkey after password step-up; a fresh session then used a signed passkey assertion for step-up and revoked itself. The browser returned to `/login`. Mobile (390px) and desktop layouts were inspected. No physical authenticator used.
- EF reported no pending model changes: Version3 uses the existing M19 passkey table. Email transport used a capturing double; live delivery, the complete historical PostgreSQL suite and browser email/TOTP reset flows were not exercised in this slice.

## Rehearsal on synthetic accounts

1. Open `/profile`; confirm identity and language remain in the default pane. Navigate the tabs by pointer, arrows, Home and End. At 390px verify there is no horizontal page overflow.
2. Sign in from two browsers as the same test user. Inspect Sessions & Devices. Revoke only the second browser, complete step-up if prompted, then retry explicitly. Its next protected request must return 401. The current browser must remain usable. A different user's sessions must not be listed.
3. Change the password. The current password and a recently elevated session are both required. Check that the previous password no longer works and a second session cannot be used.
4. With a capturing mail transport, request an email change. Verify that neither mailbox's proof is in the HTTP response, and that only the new inbox can confirm. Use the old inbox to cancel before confirmation and, in a separate run, to reverse after confirmation. Retry the used proof: no second mutation. Disable the transport and verify that a failed request leaves the address unchanged.
5. Enroll an authenticator, generate recovery codes, then stage a replacement. A bad replacement code must leave the original key working. Completing the replacement must invalidate previous recovery codes. Verify that recovery login needs a password-verified challenge, cannot reuse a spent code, and does not satisfy MFA-required business approvals by itself.
6. Register a passkey using the browser ceremony. Verify the credential is visible only to its owner, can satisfy step-up, and can be removed. Check that an unconfigured relying party does not falsely report successful enrollment.
7. Open Security Activity in each account. Check that only that account's events appear and there are no edit or delete actions.

Use local test mail only. Never attach authentication traces, email proofs, recovery codes, TOTP keys, passwords, or SMTP credentials to a support ticket.
