# S37 — Multi-book

## Scope and delegated policy

General Ledger owns accounting books, book-scoped journal requests and posted journal metadata. S37 implements one commercial book represented by the existing nullable book reference and user-created adjustment-only books for fiscal corrections. A secondary full operational book, parallel subledger, alternate chart of accounts, tax book, or consolidation book is out of scope. Existing journals remain in the commercial book without rewriting historical rows.

An adjustment book is tenant/entity scoped, active, immutable in identity, and limited to balanced manual journals and linked manual reversals. It has a separate open/closed status for each financial period; the calendar supplies dates only. An open adjustment-book period accepts fiscal corrections even after commercial close or lock. Book period closure never changes the entity's commercial period, and commercial close does not close an adjustment book. The same recent-authenticated independent approver and immutable-source rules apply to journal requests.

## Persistence and ownership

The General Ledger module owns gl.accounting_books and gl.accounting_book_periods. The book has a composite tenant/entity identity, code, name, ADJUSTMENT kind, active status, and audit timestamps. Book periods reference the entity financial period and carry OPEN/CLOSED, close actor/time/note, and a concurrency version. PostgreSQL forced RLS denies missing tenant context and permits the runtime role to read, insert books, and update only guarded book-period status columns through the service.

gl.journal_entries and gl.journal_requests gain nullable accounting_book_id. Null is the existing commercial book; a non-null value must reference an adjustment book in the same tenant/entity. Journal lines remain owned by their immutable header. Book identity is included in payload hashes and API output. No ordinary subledger writer may select an adjustment book.

## API and flow

- GET /finance/books lists adjustment books; the existing commercial ledger is the default.
- POST /finance/books creates an adjustment book and materializes open rows for the entity's financial periods.
- GET /finance/books/{bookId}/periods reads book-period status.
- POST /finance/books/{bookId}/periods/{periodId}/close and /reopen require a period approver with recent authentication and record actor, reason and resulting version in the append-only audit log.
- Existing journal-request submission accepts optional bookId; list/detail surfaces filter and display it.

Create, list, and journal preparation require entity grants. Close/reopen requires the period-approval grant. Every selector is resolved against tenant and entity membership before querying book data. Journal request replay includes the book in the payload hash and cannot replay across books.

## State and controls

adjustment book: ACTIVE
book period: OPEN --independent close--> CLOSED --independent reopen--> OPEN
journal request: PENDING --independent approval--> APPROVED/posted

Book period close locks the row and rejects later book postings atomically. Reopen requires a reason and recent authentication; it does not reopen the commercial period. Posted book journals remain immutable and corrections use linked reversals in the same book.

## UI and verification

Finance receives a Multi-book tab showing the commercial book, adjustment-book creation, book-period statuses, close/reopen controls, and book-scoped journal history. Controls remain permission-aware and register-read errors do not hide authorized preparation controls. The UI never presents an adjustment book as a parallel statutory ledger.

Unit tests cover book state and journal validation. PostgreSQL tests cover forced RLS, missing tenant context, hostile book/entity selectors, per-book close, book journal posting and replay, commercial isolation, and migration round trip. Web tests cover permission-aware controls and book selection. Chromium covers create, close, prepare, approve, reopen, and responsive display.
