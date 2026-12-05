from typing import Any
from uuid import UUID

from pydantic_ai import RunContext

from athera_assistant.tools.deps import ToolDeps
from athera_assistant.tools.runtime import read
from athera_assistant.tools.spec import PO_DETAIL_HEADER, PO_HEADER, PO_LINE, ToolSpec

ORDER_STATUSES = frozenset(
    {"DRAFT", "PENDING_APPROVAL", "APPROVED", "CLOSED", "CANCELLED"}
)


def shape_purchase_order(payload: dict[str, Any], _: dict[str, Any]) -> dict[str, Any]:
    rows = payload.get("revisions")
    if not isinstance(rows, list):
        return payload
    approved_id = payload.get("currentApprovedRevisionId")
    if approved_id:
        chosen = [r for r in rows if str(r.get("revisionId")) == str(approved_id)]
    else:
        chosen = (
            [max(rows, key=lambda r: int(r.get("revisionNumber") or 0))] if rows else []
        )
    return dict(payload) | {"revisions": chosen}


async def list_purchase_orders(
    ctx: RunContext[ToolDeps], search: str | None = None, status: str | None = None
) -> dict[str, Any]:
    return await read(
        ctx, LIST_PURCHASE_ORDERS, query={"search": search, "status": status}
    )


LIST_PURCHASE_ORDERS = ToolSpec(
    "list_purchase_orders",
    "List purchase orders, optionally by number, supplier text or status, with ordered, accepted and remaining quantity.",
    "ListPurchaseOrders",
    "/api/workspaces/{tenantId}/entities/{entityId}/procurement/purchase-orders",
    ("search", "status"),
    {"search": "search", "status": "status"},
    frozenset({"procurement.read", "procurement.manage", "procurement.approve"}),
    PO_HEADER,
    "items",
    25,
    "PURCHASE_ORDER",
    "purchaseOrderId",
    ("poNumber", "draftCode"),
    ("supplierName",),
    area="purchasing",
    function=list_purchase_orders,
    number_keys=("poNumber", "draftCode"),
    argument_values={"status": ORDER_STATUSES},
)


async def get_purchase_order(
    ctx: RunContext[ToolDeps], purchase_order_id: UUID
) -> dict[str, Any]:
    return await read(ctx, GET_PURCHASE_ORDER, path={"poId": purchase_order_id})


GET_PURCHASE_ORDER = ToolSpec(
    "get_purchase_order",
    "Read one purchase order with the lines of its approved revision (latest revision when none is approved).",
    "GetPurchaseOrderDetail",
    "/api/workspaces/{tenantId}/entities/{entityId}/procurement/purchase-orders/{poId}",
    ("purchase_order_id",),
    {},
    frozenset({"procurement.read", "procurement.manage", "procurement.approve"}),
    PO_DETAIL_HEADER
    | {"revisions": {"revisionNumber": True, "status": True, "lines": PO_LINE}},
    citation_type="PURCHASE_ORDER",
    citation_id="purchaseOrderId",
    citation_number=("poNumber", "draftCode"),
    citation_label=("supplierName",),
    area="purchasing",
    function=get_purchase_order,
    shape=shape_purchase_order,
    number_keys=("poNumber", "draftCode"),
)

SPECS = (LIST_PURCHASE_ORDERS, GET_PURCHASE_ORDER)
