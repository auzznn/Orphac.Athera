# Ask Athera assistant service

Ask Athera is the read-only assistant service for Orphac Athera. It receives a short-lived run token from the API, reads ERP records through approved GET endpoints only, and returns an answer with citations.

Trust rule: the service never writes and never receives broad credentials. Every ERP read carries the per-run `AtheraRun` token; the API remains the authorization boundary.

Run locally:

```sh
uv sync
ATHERA_ASSISTANT_SERVICE_KEY=<32+-chars> \
ATHERA_ASSISTANT_MODEL_BASE_URL=http://127.0.0.1:5320/v1 \
ATHERA_ASSISTANT_MODEL_NAME=fake-model \
uv run python -m athera_assistant
```

Run checks:

```sh
uv run ruff check .
uv run pyright
uv run pytest -q
```
