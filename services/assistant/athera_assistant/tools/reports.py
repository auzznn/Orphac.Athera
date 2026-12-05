import datetime
from typing import Any
from uuid import UUID

from pydantic_ai import RunContext

from athera_assistant.tools.deps import ToolDeps
from athera_assistant.tools.runtime import project, read
from athera_assistant.tools.spec import ToolSpec, scalar

PERMISSIONS = frozenset(
    {"finance.read", "finance.config.manage", "finance.journal.post"}
)

TB_TOTALS = scalar(
    "periodCode",
    "totalOpeningDebit",
    "totalOpeningCredit",
    "totalPeriodDebit",
    "totalPeriodCredit",
    "totalEndingDebit",
    "totalEndingCredit",
    "isBalanced",
)
PL_TOTALS = scalar("totalRevenue", "totalExpense", "netIncome")
BS_TOTALS = scalar(
    "totalAssets",
    "totalLiabilities",
    "totalEquity",
    "currentEarnings",
    "totalLiabilitiesAndEquity",
    "isBalanced",
)
CF_TOTALS = scalar(
    "netIncome",
    "netChangeInCash",
    "openingCash",
    "closingCash",
    "isReconciled",
)
RECONCILIATION = scalar(
    "purposeCode",
    "controlLabel",
    "accountCode",
    "accountName",
    "glBalance",
    "subledgerBalance",
    "varianceAmount",
    "status",
)
AGING = scalar(
    "currentAmount",
    "days1To30Amount",
    "days31To60Amount",
    "days61To90Amount",
    "over90Amount",
    "totalOpenAmount",
    "openItemCount",
)
GENERIC_ROW = scalar(
    "accountId",
    "accountCode",
    "accountName",
    "accountType",
    "amount",
    "debitAmount",
    "creditAmount",
    "openingDebit",
    "openingCredit",
    "periodDebit",
    "periodCredit",
    "endingDebit",
    "endingCredit",
    "netAmount",
    "total",
    "budgetAmount",
    "actualAmount",
)


def cap_rows(rows: Any, cap: int = 60) -> dict[str, Any]:
    if not isinstance(rows, list):
        rows = []
    cut = rows[:cap]
    return {
        "items": project(cut, GENERIC_ROW),
        "total": len(rows),
        "truncated": len(rows) > len(cut),
    }


def shape_reports(payload: dict[str, Any], _: dict[str, Any]) -> dict[str, Any]:
    out: dict[str, Any] = {}
    tb = payload.get("trialBalance")
    if isinstance(tb, dict):
        out["trialBalance"] = project(tb, TB_TOTALS) | {
            "rows": cap_rows(tb.get("rows"))
        }
    pl = payload.get("profitAndLoss")
    if isinstance(pl, dict):
        out["profitAndLoss"] = project(pl, PL_TOTALS) | {
            "revenueLines": cap_rows(pl.get("revenueLines")),
            "expenseLines": cap_rows(pl.get("expenseLines")),
        }
    bs = payload.get("balanceSheet")
    if isinstance(bs, dict):
        out["balanceSheet"] = project(bs, BS_TOTALS) | {
            "assetLines": cap_rows(bs.get("assetLines")),
            "liabilityLines": cap_rows(bs.get("liabilityLines")),
            "equityLines": cap_rows(bs.get("equityLines")),
        }
    cf = payload.get("cashFlow")
    if isinstance(cf, dict):
        out["cashFlow"] = project(cf, CF_TOTALS) | {
            "operatingLines": cap_rows(cf.get("operatingLines")),
            "financingLines": cap_rows(cf.get("financingLines")),
        }
    recs = payload.get("reconciliations")
    if isinstance(recs, list):
        cut = recs[:60]
        out["reconciliations"] = {
            "items": project(cut, RECONCILIATION),
            "total": len(recs),
            "truncated": len(recs) > len(cut),
        }
    for key in ("apAging", "arAging"):
        aging = payload.get(key)
        if isinstance(aging, dict):
            out[key] = project(aging, AGING)
    return out


async def get_financial_reports(
    ctx: RunContext[ToolDeps],
    period_id: UUID | None = None,
    from_period_id: UUID | None = None,
    to_period_id: UUID | None = None,
    as_of_date: datetime.date | None = None,
) -> dict[str, Any]:
    return await read(
        ctx,
        GET_FINANCIAL_REPORTS,
        query={
            "periodId": period_id,
            "fromPeriodId": from_period_id,
            "toPeriodId": to_period_id,
            "asOfDate": as_of_date.isoformat() if as_of_date else None,
        },
    )


GET_FINANCIAL_REPORTS = ToolSpec(
    "get_financial_reports",
    "Trial balance, profit and loss, balance sheet, cash flow, control reconciliations and payables and receivables ageing for one period, a range of periods or a date.",
    "GetAccountingReportsOverview",
    "/api/workspaces/{tenantId}/entities/{entityId}/reports/overview",
    ("period_id", "from_period_id", "to_period_id", "as_of_date"),
    {
        "period_id": "periodId",
        "from_period_id": "fromPeriodId",
        "to_period_id": "toPeriodId",
        "as_of_date": "asOfDate",
    },
    PERMISSIONS,
    {
        "trialBalance": TB_TOTALS,
        "profitAndLoss": PL_TOTALS,
        "balanceSheet": BS_TOTALS,
        "cashFlow": CF_TOTALS,
        "reconciliations": RECONCILIATION,
        "apAging": AGING,
        "arAging": AGING,
    },
    area="financial reports",
    function=get_financial_reports,
    shape=shape_reports,
    shape_final=True,
)

CHECKLIST_ITEM = scalar("code", "required", "status", "detail")
UNINVOICED = scalar(
    "shipmentNumber",
    "dispatchDate",
    "customerName",
    "itemCode",
    "itemName",
    "uninvoicedQuantity",
)


def shape_checklist(payload: dict[str, Any], _: dict[str, Any]) -> dict[str, Any]:
    out: dict[str, Any] = {
        "periodId": payload.get("periodId"),
        "periodCode": payload.get("periodCode"),
        "periodStatus": payload.get("periodStatus"),
        "apLocked": payload.get("apLocked"),
        "arLocked": payload.get("arLocked"),
        "allLocked": payload.get("allLocked"),
    }
    items = payload.get("items", [])
    if not isinstance(items, list):
        items = []
    out["items"] = project(items[:40], CHECKLIST_ITEM)
    lines = payload.get("dispatchedUninvoicedLines", [])
    if not isinstance(lines, list):
        lines = []
    cut = lines[:25]
    out["dispatchedUninvoicedLines"] = {
        "items": project(cut, UNINVOICED),
        "total": len(lines),
        "truncated": len(lines) > len(cut),
    }
    return out


async def get_period_close_checklist(
    ctx: RunContext[ToolDeps], period_id: UUID
) -> dict[str, Any]:
    return await read(ctx, GET_PERIOD_CLOSE_CHECKLIST, path={"periodId": period_id})


GET_PERIOD_CLOSE_CHECKLIST = ToolSpec(
    "get_period_close_checklist",
    "Close checklist of one period: each task, its state and what still blocks the close.",
    "GetPeriodCloseChecklist",
    "/api/workspaces/{tenantId}/entities/{entityId}/reports/periods/{periodId}/checklist",
    ("period_id",),
    {},
    PERMISSIONS,
    {
        "periodId": True,
        "periodCode": True,
        "periodStatus": True,
        "apLocked": True,
        "arLocked": True,
        "allLocked": True,
        "items": CHECKLIST_ITEM,
        "dispatchedUninvoicedLines": UNINVOICED,
    },
    area="financial reports",
    function=get_period_close_checklist,
    shape=shape_checklist,
    shape_final=True,
)

SPECS = (GET_FINANCIAL_REPORTS, GET_PERIOD_CLOSE_CHECKLIST)
