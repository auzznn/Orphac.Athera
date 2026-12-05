from typing import Any
from uuid import UUID

from pydantic_ai import RunContext

from athera_assistant.tools.deps import ToolDeps
from athera_assistant.tools.runtime import project, read
from athera_assistant.tools.spec import (
    SO_DETAIL_HEADER,
    SO_HEADER,
    SO_LINE,
    ToolSpec,
    scalar,
)

ORDER_STATUSES = frozenset(
    {"DRAFT", "PENDING_APPROVAL", "APPROVED", "CLOSED", "CANCELLED"}
)
SALES_PERMISSIONS = frozenset({"sales.read", "sales.manage", "sales.approve"})
FULFILLMENT_PERMISSIONS = frozenset(
    {
        "inventory.read",
        "inventory.manage",
        "sales.read",
        "sales.manage",
        "sales.approve",
    }
)
RESERVATION_PROJECTION = scalar(
    "reservationNumber",
    "salesOrderId",
    "salesOrderNumber",
    "itemCode",
    "remainingReservedBaseQuantity",
    "status",
    "createdAtUtc",
)
PICK_PROJECTION = scalar(
    "pickNumber",
    "salesOrderId",
    "salesOrderNumber",
    "status",
    "totalRequestedBaseQuantity",
    "totalPickedBaseQuantity",
    "totalDispatchedBaseQuantity",
    "createdAtUtc",
)
SHIPMENT_PROJECTION = scalar(
    "shipmentNumber",
    "salesOrderId",
    "salesOrderNumber",
    "status",
    "dispatchDate",
    "carrierName",
    "totalDispatchedBaseQuantity",
    "deliveredAtUtc",
    "deliveryConfirmedByName",
)


def shape_sales_order(payload: dict[str, Any], _: dict[str, Any]) -> dict[str, Any]:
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


def shape_fulfillment(
    payload: dict[str, Any], arguments: dict[str, Any]
) -> dict[str, Any]:
    sales_order_id = arguments.get("sales_order_id")
    projections = {
        "reservations": RESERVATION_PROJECTION,
        "pickOrders": PICK_PROJECTION,
        "shipments": SHIPMENT_PROJECTION,
    }
    out: dict[str, Any] = {}
    citation_rows: list[dict[str, Any]] = []
    for key, projection in projections.items():
        rows = payload.get(key, [])
        if not isinstance(rows, list):
            rows = []
        if sales_order_id is not None:
            rows = [
                r for r in rows if str(r.get("salesOrderId")) == str(sales_order_id)
            ]
        cut = rows[:25]
        citation_rows.extend(row for row in cut if isinstance(row, dict))
        out[key] = {
            "items": project(cut, projection),
            "total": len(rows),
            "truncated": len(rows) > len(cut),
        }
    out["_citation_rows"] = citation_rows
    return out


async def list_sales_orders(
    ctx: RunContext[ToolDeps], search: str | None = None, status: str | None = None
) -> dict[str, Any]:
    return await read(
        ctx, LIST_SALES_ORDERS, query={"search": search, "status": status}
    )


LIST_SALES_ORDERS = ToolSpec(
    "list_sales_orders",
    "List sales orders, optionally by number, customer text, the customer's own reference or status, with ordered, reserved, dispatched and billed quantity.",
    "ListSalesOrders",
    "/api/workspaces/{tenantId}/entities/{entityId}/sales-orders",
    ("search", "status"),
    {"search": "search", "status": "status"},
    SALES_PERMISSIONS,
    SO_HEADER,
    "items",
    25,
    "SALES_ORDER",
    "salesOrderId",
    ("soNumber", "draftCode"),
    ("customerName",),
    area="sales orders",
    function=list_sales_orders,
    number_keys=("soNumber", "draftCode"),
    argument_values={"status": ORDER_STATUSES},
)


async def get_sales_order(
    ctx: RunContext[ToolDeps], sales_order_id: UUID
) -> dict[str, Any]:
    return await read(ctx, GET_SALES_ORDER, path={"salesOrderId": sales_order_id})


GET_SALES_ORDER = ToolSpec(
    "get_sales_order",
    "Read one sales order with the lines of its approved revision (latest when none is approved), including reserved, dispatched and billed quantity per line.",
    "GetSalesOrderDetail",
    "/api/workspaces/{tenantId}/entities/{entityId}/sales-orders/{salesOrderId}",
    ("sales_order_id",),
    {},
    SALES_PERMISSIONS,
    SO_DETAIL_HEADER
    | {"revisions": {"revisionNumber": True, "status": True, "lines": SO_LINE}},
    citation_type="SALES_ORDER",
    citation_id="salesOrderId",
    citation_number=("soNumber", "draftCode"),
    citation_label=("customerName",),
    area="sales orders",
    function=get_sales_order,
    shape=shape_sales_order,
    number_keys=("soNumber", "draftCode"),
)


async def get_fulfillment_status(
    ctx: RunContext[ToolDeps], sales_order_id: UUID | None = None
) -> dict[str, Any]:
    return await read(
        ctx,
        GET_FULFILLMENT_STATUS,
        arguments={"sales_order_id": sales_order_id},
    )


GET_FULFILLMENT_STATUS = ToolSpec(
    "get_fulfillment_status",
    "Reservations, pick orders and shipments, optionally for one sales order.",
    "GetFulfillmentOverview",
    "/api/workspaces/{tenantId}/entities/{entityId}/fulfillment/overview",
    ("sales_order_id",),
    {},
    FULFILLMENT_PERMISSIONS,
    {
        "reservations": RESERVATION_PROJECTION,
        "pickOrders": PICK_PROJECTION,
        "shipments": SHIPMENT_PROJECTION,
    },
    citation_type="SALES_ORDER",
    citation_id="salesOrderId",
    citation_number=("salesOrderNumber",),
    citation_label=("customerName",),
    area="fulfilment",
    function=get_fulfillment_status,
    shape=shape_fulfillment,
    shape_final=True,
)

SPECS = (LIST_SALES_ORDERS, GET_SALES_ORDER, GET_FULFILLMENT_STATUS)
