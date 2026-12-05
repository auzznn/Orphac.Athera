from typing import Any

from pydantic_ai import RunContext

from athera_assistant.tools.deps import ToolDeps
from athera_assistant.tools.runtime import project, read
from athera_assistant.tools.spec import ToolSpec, scalar

PERMISSIONS = frozenset(
    {
        "finance.read",
        "finance.config.manage",
        "finance.journal.post",
        "procurement.read",
        "procurement.manage",
        "ap.read",
        "ap.manage",
        "sales.read",
        "sales.manage",
        "inventory.read",
        "inventory.manage",
        "admin.read",
        "admin.manage",
    }
)

DOCUMENT = scalar(
    "documentId",
    "documentNumber",
    "fileName",
    "contentType",
    "category",
    "scanStatus",
    "sourceModule",
    "sourceDocumentType",
    "sourceDocumentNumber",
    "createdAtUtc",
)
EXCEPTION = scalar(
    "exceptionId",
    "category",
    "severity",
    "referenceNumber",
    "title",
    "detail",
    "occurredAtUtc",
)
COUNTS = scalar(
    "totalDocuments",
    "totalExceptions",
    "pendingOutboxCount",
    "failedOutboxCount",
)


def shape_overview(payload: dict[str, Any], _: dict[str, Any]) -> dict[str, Any]:
    out: dict[str, Any] = {k: payload[k] for k in COUNTS if k in payload}
    for key, cap, projection in (
        ("documents", 25, DOCUMENT),
        ("exceptions", 25, EXCEPTION),
    ):
        rows = payload.get(key, [])
        if not isinstance(rows, list):
            rows = []
        cut = rows[:cap]
        out[key] = {
            "items": project(cut, projection),
            "total": len(rows),
            "truncated": len(rows) > len(cut),
        }
    return out


async def get_documents_overview(
    ctx: RunContext[ToolDeps], query: str | None = None, category: str | None = None
) -> dict[str, Any]:
    return await read(
        ctx, GET_DOCUMENTS_OVERVIEW, query={"q": query, "category": category}
    )


GET_DOCUMENTS_OVERVIEW = ToolSpec(
    "get_documents_overview",
    "Register of business documents linked to records, operational exceptions and outbox state. It lists documents; it cannot open files.",
    "GetDocumentsOverview",
    "/api/workspaces/{tenantId}/entities/{entityId}/documents/overview",
    ("query", "category"),
    {"query": "q", "category": "category"},
    PERMISSIONS,
    {"documents": DOCUMENT, "exceptions": EXCEPTION} | COUNTS,
    area="documents",
    function=get_documents_overview,
    shape=shape_overview,
    shape_final=True,
)

SPECS = (GET_DOCUMENTS_OVERVIEW,)
