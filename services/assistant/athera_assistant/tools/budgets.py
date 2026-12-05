from typing import Any
from uuid import UUID

from pydantic_ai import RunContext

from athera_assistant.tools.deps import ToolDeps
from athera_assistant.tools.runtime import project, read
from athera_assistant.tools.spec import ToolSpec, scalar

PERMISSIONS = frozenset(
    {"finance.read", "finance.journal.post", "finance.config.manage"}
)

VERSION = scalar(
    "budgetVersionId",
    "code",
    "name",
    "fiscalYear",
    "category",
    "status",
)


def shape_versions(payload: Any, _: dict[str, Any]) -> dict[str, Any]:
    rows = (
        payload
        if isinstance(payload, list)
        else payload.get("items", [])
        if isinstance(payload, dict)
        else []
    )
    if not isinstance(rows, list):
        rows = []
    cut = rows[:25]
    return {
        "items": project(cut, VERSION),
        "total": len(rows),
        "truncated": len(rows) > len(cut),
    }


async def list_budget_versions(ctx: RunContext[ToolDeps]) -> dict[str, Any]:
    return await read(ctx, LIST_BUDGET_VERSIONS)


LIST_BUDGET_VERSIONS = ToolSpec(
    "list_budget_versions",
    "Budget versions by fiscal year.",
    "ListBudgetVersions",
    "/api/workspaces/{tenantId}/entities/{entityId}/finance/budgets",
    (),
    {},
    PERMISSIONS,
    VERSION,
    area="budgets",
    function=list_budget_versions,
    shape=shape_versions,
    shape_final=True,
)

BVA_ROW = scalar(
    "accountId",
    "accountCode",
    "accountName",
    "accountType",
    "budgetAmount",
    "actualAmount",
    "favorableVariance",
    "variancePercent",
)
BVA_TOTALS = scalar(
    "budgetCode",
    "budgetName",
    "fiscalYear",
    "totalBudgetRevenue",
    "totalActualRevenue",
    "totalBudgetExpense",
    "totalActualExpense",
    "budgetNetIncome",
    "actualNetIncome",
    "netIncomeVariance",
)


def shape_bva(payload: dict[str, Any], _: dict[str, Any]) -> dict[str, Any]:
    out = project(payload, BVA_TOTALS)
    rows = payload.get("rows", [])
    if not isinstance(rows, list):
        rows = []
    cut = rows[:60]
    out["rows"] = {
        "items": project(cut, BVA_ROW),
        "total": len(rows),
        "truncated": len(rows) > len(cut),
    }
    return out


async def get_budget_vs_actual(
    ctx: RunContext[ToolDeps],
    budget_version_id: UUID,
    from_period_number: str | None = None,
    to_period_number: str | None = None,
) -> dict[str, Any]:
    return await read(
        ctx,
        GET_BUDGET_VS_ACTUAL,
        query={
            "budgetVersionId": budget_version_id,
            "fromPeriodNumber": from_period_number,
            "toPeriodNumber": to_period_number,
        },
    )


GET_BUDGET_VS_ACTUAL = ToolSpec(
    "get_budget_vs_actual",
    "Budget against actual for one budget version, optionally for a range of periods.",
    "GetBudgetVsActualReport",
    "/api/workspaces/{tenantId}/entities/{entityId}/reports/budget-vs-actual",
    ("budget_version_id", "from_period_number", "to_period_number"),
    {
        "budget_version_id": "budgetVersionId",
        "from_period_number": "fromPeriodNumber",
        "to_period_number": "toPeriodNumber",
    },
    PERMISSIONS,
    BVA_TOTALS | {"rows": BVA_ROW},
    area="budgets",
    function=get_budget_vs_actual,
    shape=shape_bva,
    shape_final=True,
)

SPECS = (LIST_BUDGET_VERSIONS, GET_BUDGET_VS_ACTUAL)
