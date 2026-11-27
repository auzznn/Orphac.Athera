# Ponytail review — local development operator console

What this change does: adds a Development-only operator gate, a paused subscription flag with narrow PostgreSQL write authority, three focused API routes, and one focused console page. It reuses the existing session, CSRF, step-up, audit/outbox, confirmation-dialog, typography, and Stone surface patterns.

Verdict: corrected review findings are closed; suitable for Owner review.

Checked: operator identity and seed fail-closed path; route registration and recent-auth/CSRF arrangement; target validation order; single-transaction user creation and duplicate handling; conditional subscription update; RLS policy shape and Down migration; paused-access consumers; stale response/workspace reset behavior in the page; focused PostgreSQL and two-context browser coverage. Expected load is a small local development team, not production traffic.

Review iterations found and corrected harness credential exposure risk, Npgsql password escaping loss, prepare-mode connection-string disclosure, paused-form availability, stale receipt entity labeling, duplicate-create classification, and audit transition wording. No unresolved must-fix finding remains in the reviewed scope.
