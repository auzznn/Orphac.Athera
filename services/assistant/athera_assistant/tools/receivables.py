import datetime
from typing import Any
from uuid import UUID

from pydantic_ai import RunContext

from athera_assistant.tools.deps import ToolDeps
from athera_assistant.tools.runtime import project, read
from athera_assistant.tools.spec import ToolSpec, scalar

PERMISSIONS = frozenset(
    {
        "finance.read",
        "finance.journal.post",
        "sales.read",
        "sales.manage",
        "sales.approve",
    }
)
CREDIT_EXPOSURE_PERMISSIONS = frozenset(
    {"finance.read", "finance.journal.post", "finance.config.manage"}
)

AGING = scalar(
    "asOfDate",
    "currentTotal",
    "days1To30Total",
    "days31To60Total",
    "days61To90Total",
    "over90Total",
    "totalOpenReceivables",
    "totalUnappliedReceipts",
)
OPEN_RECEIVABLE = scalar(
    "receivableId",
    "receivableNumber",
    "invoiceNumber",
    "customerCode",
    "customerName",
    "invoiceDate",
    "dueDate",
    "originalAmount",
    "openAmount",
    "status",
)
RECEIPT = scalar(
    "receiptId",
    "receiptNumber",
    "customerCode",
    "customerName",
    "receiptDate",
    "currencyCode",
    "receiptAmount",
    "allocatedAmount",
    "unappliedAmount",
    "status",
)


def shape_overview(payload: dict[str, Any], _: dict[str, Any]) -> dict[str, Any]:
    aging = payload.get("aging")
    out: dict[str, Any] = {}
    if isinstance(aging, dict):
        out["aging"] = project(aging, AGING)
    citation_rows: list[dict[str, Any]] = []
    for key, cap, projection in (
        ("openReceivables", 25, OPEN_RECEIVABLE),
        ("receipts", 25, RECEIPT),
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
    out["_citation_rows"] = citation_rows
    return out


async def get_receivables_overview(
    ctx: RunContext[ToolDeps], as_of_date: datetime.date | None = None
) -> dict[str, Any]:
    return await read(
        ctx,
        GET_RECEIVABLES_OVERVIEW,
        query={"asOfDate": as_of_date.isoformat() if as_of_date else None},
    )


GET_RECEIVABLES_OVERVIEW = ToolSpec(
    "get_receivables_overview",
    "Receivables ageing, open customer receivables and customer receipts, optionally as of a date.",
    "GetReceivablesOverview",
    "/api/workspaces/{tenantId}/entities/{entityId}/receivables/overview",
    ("as_of_date",),
    {},
    PERMISSIONS,
    {"aging": AGING, "openReceivables": OPEN_RECEIVABLE, "receipts": RECEIPT},
    area="receivables",
    function=get_receivables_overview,
    shape=shape_overview,
    shape_final=True,
    number_keys=("receivableNumber",),
)


async def get_customer_credit_exposure(
    ctx: RunContext[ToolDeps], partner_id: UUID
) -> dict[str, Any]:
    return await read(ctx, GET_CUSTOMER_CREDIT_EXPOSURE, path={"partnerId": partner_id})


GET_CUSTOMER_CREDIT_EXPOSURE = ToolSpec(
    "get_customer_credit_exposure",
    "Credit limit, open receivables, open orders and total exposure of one customer.",
    "GetCustomerCreditExposure",
    "/api/workspaces/{tenantId}/entities/{entityId}/receivables/customers/{partnerId}/credit-exposure",
    ("partner_id",),
    {},
    CREDIT_EXPOSURE_PERMISSIONS,
    scalar(
        "partnerId",
        "creditLimitIdr",
        "openReceivablesIdr",
        "openSalesOrdersIdr",
        "totalExposureIdr",
        "exceedsLimit",
    ),
    area="receivables",
    function=get_customer_credit_exposure,
)

SPECS = (GET_RECEIVABLES_OVERVIEW, GET_CUSTOMER_CREDIT_EXPOSURE)
