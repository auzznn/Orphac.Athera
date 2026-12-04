# ATH-ADR-ASSISTANT-001 - Assistant service: amendment to ATH-ADR-STACK-001

**Recorded:** 2026-12-04 | **Decision source:** Owner session instruction, `ATH-CR-018` (unsigned) | **Implementation status:** not yet built or verified.

## Context
`ATH-ADR-STACK-001` fixes one ASP.NET Core modular monolith and rules out microservices. The Owner asked for an assistant built as a separate Python service on a self-hosted model. This record amends the stack decision for that one service and states what the service may and may not do.

## Decision
- One additional service: `services/assistant/`, Python 3.13+, FastAPI, Pydantic AI, managed with `uv`.
- The model is reached through an OpenAI-compatible HTTP endpoint that we host. The service refuses a model host that is not loopback, a private address or an explicitly listed host.
- The service is **stateless and credential-free**: no database connection, no user store, no ERP password or cookie, no file storage.
- The ASP.NET API remains the only credential authority, the only PostgreSQL client and the only writer of business records. Everything else in `ATH-ADR-STACK-001` is unchanged.

## Request path
```
Browser -> Next BFF /api/[...path] -> ASP.NET API  /api/workspaces/{t}/entities/{e}/assistant/*
                                        | session cookie, CSRF, assistant.use, tenant scope
                                        | writes the run row, mints a run token
                                        v
                           assistant service  POST /v1/runs   (service key, loopback)
                                        | agent loop <-> self-hosted model
                                        | tools = GET requests to the API with the run token
                                        v
                           ASP.NET API  (listed GET endpoints only; the person's own permissions; every read logged)
```

## Trust boundaries
1. **Browser to API:** unchanged. The browser never talks to the assistant service and never sees a run token. The BFF does not forward `Authorization`.
2. **API to service:** the API calls the service with a shared service key. The person's session cookie is never sent; replaying a rotated session handle would sign the account out (M21).
3. **Service to API (run token):** minted by the API inside an authenticated, CSRF-checked request, with ASP.NET Data Protection (`Athera.AssistantRun.v1`, time-limited). It carries run, actor, tenant and entity IDs. A request bearing it is accepted only when all of these hold:
   - the method is `GET`;
   - the route's tenant and entity equal the token's;
   - the endpoint's name is on the central list `AssistantReadableEndpoints`;
   - the run is still `RUNNING` and belongs to that actor.
   The request is logged before it is served. The existing endpoint then applies the actor's entity grants and RLS exactly as for a browser request. Any other request with a run token is refused.
4. **Service to model:** prompts and record excerpts go to the self-hosted model only.

## What this protects, and what it does not
- A model that is wrong, manipulated by text in a record or a PDF, or badly prompted **cannot write**: the service has no write path, and the API refuses unsafe methods from it.
- It **cannot read outside the asking person's permissions**, another legal entity or another tenant: the token is bound to one actor and one entity, and normal authorization and RLS still run.
- It **cannot read endpoints that are not listed** (file downloads, exports, account and session endpoints, administration).
- A compromised assistant host could read what the asking person can read in that entity through listed endpoints **while a run is in progress**, and could return a false answer. It could not confirm a draft, because confirmation needs the person's session and CSRF token.
- As everywhere in Athera, RLS is defense in depth and does not withstand a compromised API process.
- A draft confirmed by a person is that person's act. The system shows what the model extracted and where it came from; it does not verify that a customer's document is genuine.

## Evidence
The API, not the service, stores evidence in the `assistant` schema under forced RLS: runs (question, answer, citations, transcript, model and prompt version, usage, failure code), one row per read attempted with a run token, and from S44 attachments and proposals with their decisions. Completed runs and decided proposals cannot be changed. An audit event is appended for each finished run and each decision.

## Operations
- The service binds to loopback by default. Any other placement needs TLS and network restriction between API and service, decided with deployment.
- Leaving `Assistant:ServiceUrl` unset disables the feature; the rest of Athera is unaffected.
- No production deployment, paid infrastructure or hosted model is authorized by this record.

## Verification gates
S43 proves, on real PostgreSQL with the low-privilege role, that a run token cannot write, cannot leave its entity, cannot reach unlisted endpoints, cannot outlive its run, and that assistant rows are isolated by tenant and by person. S44 proves a draft is created only by a person's confirmation, once, in one transaction with its evidence.
