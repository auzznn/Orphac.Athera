# Ask Athera conversation controls

D1–D6 follow the Ask Athera chat handover. The existing ASP.NET assistant module owns the conversation and its evidence. The service still runs the same read-only tools against the self-hosted model.

- A client can request server-sent events from the existing run path. The API streams the run IDs and text, then sends the saved result or a terminal error. JSON clients still get the existing request/response flow. Partial text is provisional. An interrupted run does not store an answer or a proposal.
- Stop is scoped to the actor, tenant and legal entity. Stop and completion compete for the same database row lock. A cancelled run becomes immutable, its read token can no longer authorize new reads, and its slot is released. The browser also closes the stream when stopping.
- The activity disclosure reports elapsed time and the chronological list of requests recorded in the run-read audit, using localized activity labels. It exposes no model reasoning, transcript, read arguments, or authorization details.
- Each actor can record one helpful or unhelpful rating on their own completed response. Repeating the same request is idempotent. Feedback is a new audit event and does not update the run.
- Editing keeps the selected message's context and attachment and starts a new thread from its preceding turns. A link to the replaced run preserves lineage. The earlier thread, subsequent turns and decisions stay in evidence and the user can return to that conversation. The new branch supplies the model with the visible prefix only.
- The panel renders a limited set of Markdown elements for completed answers. Lists, emphasis and tables are supported. HTML, images and clickable links are excluded. Verified sources keep their existing navigation.

Verify PostgreSQL migration and runtime role, actor and entity boundaries, cancellation and completion, branch history and feedback persistence. Exercise the Python streaming contract, web client and proxy, Markdown rendering and the full Chromium suite. Product Owner acceptance remains pending.
