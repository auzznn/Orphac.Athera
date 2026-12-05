from typing import Any
from uuid import UUID

from pydantic_ai import RunContext

from athera_assistant.tools.deps import ToolDeps
from athera_assistant.tools.runtime import project, read
from athera_assistant.tools.spec import ToolSpec, scalar

PERMISSIONS = frozenset(
    {
        "procurement.read",
        "procurement.manage",
        "procurement.approve",
        "receiving.read",
        "receiving.manage",
        "receiving.accept",
        "inventory.read",
        "inventory.manage",
        "quality.inspect",
        "ap.read",
        "ap.manage",
        "ap.approve",
        "ap.post",
    }
)

RETURN = scalar(
    "supplierReturnId",
    "draftCode",
    "returnNumber",
    "returnCaseType",
    "resolutionMode",
    "poNumberSnapshot",
    "receiptNumberSnapshot",
    "billNumberSnapshot",
    "supplierLegalNameSnapshot",
    "returnDate",
    "status",
    "totalReturnedBaseQuantity",
    "totalCreditNoteAmount",
)
AUTHORIZATION = scalar(
    "replacementAuthorizationId",
    "authorizationNumber",
    "returnNumber",
    "poNumber",
    "itemCode",
    "itemName",
    "authorizedBaseQuantity",
    "remainingBaseQuantity",
    "status",
)
CREDIT = scalar(
    "supplierCreditId",
    "creditNumber",
    "returnNumber",
    "billNumber",
    "supplierLegalName",
    "postingDate",
    "subtotalCreditAmount",
    "ppnReversalAmount",
    "totalCreditAmount",
)
TOTALS = scalar(
    "pendingApprovalCount",
    "openReplacementCount",
    "openReplacementUnitsTotal",
    "unbilledGrniReversedTotalIdr",
    "supplierCreditNotesTotalIdr",
)


def shape_overview(payload: dict[str, Any], _: dict[str, Any]) -> dict[str, Any]:
    out: dict[str, Any] = {k: payload[k] for k in TOTALS if k in payload}
    citation_rows: list[dict[str, Any]] = []
    for key, cap, projection in (
        ("returns", 25, RETURN),
        ("replacementAuthorizations", 25, AUTHORIZATION),
        ("supplierCredits", 25, CREDIT),
    ):
        rows = payload.get(key, [])
        if not isinstance(rows, list):
            rows = []
        cut = rows[:cap]
        if key == "returns":
            citation_rows.extend(r for r in cut if isinstance(r, dict))
        out[key] = {
            "items": project(cut, projection),
            "total": len(rows),
            "truncated": len(rows) > len(cut),
        }
    out["_citation_rows"] = citation_rows
    return out


async def get_returns_overview(ctx: RunContext[ToolDeps]) -> dict[str, Any]:
    return await read(ctx, GET_RETURNS_OVERVIEW)


GET_RETURNS_OVERVIEW = ToolSpec(
    "get_returns_overview",
    "Supplier returns, replacement authorizations and supplier credits, with what awaits approval.",
    "GetReturnsOverview",
    "/api/workspaces/{tenantId}/entities/{entityId}/returns/overview",
    (),
    {},
    PERMISSIONS,
    {
        "returns": RETURN,
        "replacementAuthorizations": AUTHORIZATION,
        "supplierCredits": CREDIT,
    }
    | TOTALS,
    citation_type="SUPPLIER_RETURN",
    citation_id="supplierReturnId",
    citation_number=("returnNumber", "draftCode"),
    citation_label=("supplierLegalNameSnapshot",),
    area="supplier returns",
    function=get_returns_overview,
    shape=shape_overview,
    shape_final=True,
    number_keys=("returnNumber", "draftCode"),
)

RETURN_LINE = scalar(
    "lineNumber",
    "itemCode",
    "itemName",
    "baseUomCode",
    "returnedBaseQuantity",
    "inventoryCreditAmount",
    "creditSubtotalAmount",
    "ppnReversalAmount",
    "totalCreditAmount",
)


async def get_supplier_return(
    ctx: RunContext[ToolDeps], return_id: UUID
) -> dict[str, Any]:
    return await read(ctx, GET_SUPPLIER_RETURN, path={"returnId": return_id})


def shape_return_detail(payload: dict[str, Any], _: dict[str, Any]) -> dict[str, Any]:
    header = payload.get("returnHeader")
    if isinstance(header, dict):
        return dict(payload) | {
            "supplierReturnId": header.get("supplierReturnId"),
            "returnNumber": header.get("returnNumber"),
            "draftCode": header.get("draftCode"),
            "supplierLegalNameSnapshot": header.get("supplierLegalNameSnapshot"),
        }
    return payload


GET_SUPPLIER_RETURN = ToolSpec(
    "get_supplier_return",
    "Read one supplier return with its lines, replacement authorizations and supplier credit.",
    "GetSupplierReturnDetail",
    "/api/workspaces/{tenantId}/entities/{entityId}/returns/{returnId}",
    ("return_id",),
    {},
    PERMISSIONS,
    {
        "returnHeader": RETURN,
        "lines": RETURN_LINE,
        "replacementAuthorizations": AUTHORIZATION,
        "supplierCredit": True,
    },
    citation_type="SUPPLIER_RETURN",
    citation_id="supplierReturnId",
    citation_number=("returnNumber", "draftCode"),
    citation_label=("supplierLegalNameSnapshot",),
    area="supplier returns",
    function=get_supplier_return,
    shape=shape_return_detail,
    number_keys=("returnNumber", "draftCode"),
)

SPECS = (GET_RETURNS_OVERVIEW, GET_SUPPLIER_RETURN)
