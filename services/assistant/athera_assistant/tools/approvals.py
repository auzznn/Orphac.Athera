from typing import Any

from pydantic_ai import RunContext

from athera_assistant.tools.deps import ToolDeps
from athera_assistant.tools.runtime import read
from athera_assistant.tools.spec import ToolSpec, scalar


async def list_access_approval_cases(ctx: RunContext[ToolDeps]) -> dict[str, Any]:
    return await read(ctx, LIST_ACCESS_APPROVAL_CASES)


LIST_ACCESS_APPROVAL_CASES = ToolSpec(
    "list_access_approval_cases",
    "Access approval cases (requests to grant sensitive permissions) and their status.",
    "ListApprovalCases",
    "/api/workspaces/{tenantId}/entities/{entityId}/approvals/cases",
    (),
    {},
    frozenset({"approval.request", "approval.decide"}),
    scalar(
        "policyCode",
        "actionType",
        "targetPermissionCode",
        "status",
        "requestedByName",
        "requestedAtUtc",
        "decidedByName",
        "decidedAtUtc",
        "decisionReason",
    ),
    "cases",
    25,
    area="access approvals",
    function=list_access_approval_cases,
)

SPECS = (LIST_ACCESS_APPROVAL_CASES,)
