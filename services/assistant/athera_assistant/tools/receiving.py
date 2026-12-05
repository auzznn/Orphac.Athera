from typing import Any
from uuid import UUID

from pydantic_ai import RunContext

from athera_assistant.tools.deps import ToolDeps
from athera_assistant.tools.runtime import read
from athera_assistant.tools.spec import GR_LINE, ToolSpec, scalar

RECEIPT_STATUSES = frozenset(
    {
        "ARRIVED",
        "IN_DOCK_INSPECTION",
        "RELEASED_FOR_ACCEPTANCE",
        "PARTIALLY_ACCEPTED",
        "VALUED_ACCEPTED",
        "FULLY_REJECTED_UNVALUED",
    }
)
RECEIPT_LIST_PROJECTION = scalar(
    "goodsReceiptId",
    "receiptNumber",
    "purchaseOrderId",
    "poNumberSnapshot",
    "supplierCodeSnapshot",
    "supplierLegalNameSnapshot",
    "supplierDeliveryNoteNumber",
    "receivedDate",
    "status",
    "totalDeliveredBaseQuantity",
    "totalRejectedBaseQuantity",
    "totalValuedAcceptedBaseQuantity",
    "totalUnresolvedCustodyBaseQuantity",
    "totalHeldBaseQuantity",
)
RECEIPT_DETAIL_PROJECTION = scalar(
    "goodsReceiptId",
    "receiptNumber",
    "purchaseOrderId",
    "poNumberSnapshot",
    "supplierLegalNameSnapshot",
    "supplierDeliveryNoteNumber",
    "receivedDate",
    "status",
    "totalDeliveredBaseQuantity",
    "totalRejectedBaseQuantity",
    "totalValuedAcceptedBaseQuantity",
    "totalUnresolvedCustodyBaseQuantity",
    "totalReleasedBaseQuantity",
    "totalHeldBaseQuantity",
) | {
    "lines": GR_LINE,
    "valuedAcceptances": scalar(
        "valuedAcceptanceId",
        "acceptanceNumber",
        "acceptanceDate",
        "stockStatus",
        "totalAcceptedBaseQuantity",
        "totalAcceptedAmount",
    ),
}
ACCEPTANCE_HEADER = scalar(
    "valuedAcceptanceId",
    "acceptanceNumber",
    "goodsReceiptId",
    "receiptNumber",
    "purchaseOrderId",
    "poNumber",
    "supplierName",
    "acceptanceDate",
    "stockStatus",
    "currencyCode",
    "totalAcceptedBaseQuantity",
    "totalAcceptedAmount",
    "glJournalNumber",
)


async def list_goods_receipts(
    ctx: RunContext[ToolDeps],
    purchase_order_id: UUID | None = None,
    status: str | None = None,
    search: str | None = None,
) -> dict[str, Any]:
    return await read(
        ctx,
        LIST_GOODS_RECEIPTS,
        query={
            "purchase_order_id": purchase_order_id,
            "status": status,
            "search": search,
        },
    )


LIST_GOODS_RECEIPTS = ToolSpec(
    "list_goods_receipts",
    "List goods receipts, optionally for one purchase order. Use it to see what arrived against an order.",
    "ListGoodsReceipts",
    "/api/workspaces/{tenantId}/entities/{entityId}/receiving/receipts",
    ("purchase_order_id", "status", "search"),
    {"purchase_order_id": "purchaseOrderId", "status": "status", "search": "search"},
    frozenset({"receiving.read", "receiving.manage"}),
    RECEIPT_LIST_PROJECTION,
    "items",
    25,
    "GOODS_RECEIPT",
    "goodsReceiptId",
    ("receiptNumber",),
    ("supplierLegalNameSnapshot",),
    area="receiving",
    function=list_goods_receipts,
    argument_values={"status": RECEIPT_STATUSES},
)


async def get_goods_receipt(
    ctx: RunContext[ToolDeps], goods_receipt_id: UUID
) -> dict[str, Any]:
    return await read(ctx, GET_GOODS_RECEIPT, path={"receiptId": goods_receipt_id})


GET_GOODS_RECEIPT = ToolSpec(
    "get_goods_receipt",
    "Read one goods receipt with per-line delivered, held, released, rejected and accepted quantity.",
    "GetGoodsReceiptDetail",
    "/api/workspaces/{tenantId}/entities/{entityId}/receiving/receipts/{receiptId}",
    ("goods_receipt_id",),
    {},
    frozenset({"receiving.read", "receiving.manage"}),
    RECEIPT_DETAIL_PROJECTION,
    citation_type="GOODS_RECEIPT",
    citation_id="goodsReceiptId",
    citation_number=("receiptNumber",),
    citation_label=("supplierLegalNameSnapshot",),
    area="receiving",
    function=get_goods_receipt,
)


async def list_valued_acceptances(
    ctx: RunContext[ToolDeps], goods_receipt_id: UUID | None = None
) -> dict[str, Any]:
    return await read(
        ctx, LIST_VALUED_ACCEPTANCES, query={"goods_receipt_id": goods_receipt_id}
    )


LIST_VALUED_ACCEPTANCES = ToolSpec(
    "list_valued_acceptances",
    "List valued acceptances (stock taken into inventory at cost), optionally for one goods receipt.",
    "ListValuedAcceptances",
    "/api/workspaces/{tenantId}/entities/{entityId}/receiving/acceptances",
    ("goods_receipt_id",),
    {"goods_receipt_id": "receiptId"},
    frozenset({"receiving.read", "receiving.accept", "inventory.read"}),
    ACCEPTANCE_HEADER,
    "items",
    25,
    "VALUED_ACCEPTANCE",
    "valuedAcceptanceId",
    ("acceptanceNumber",),
    ("supplierName",),
    area="valued acceptances",
    function=list_valued_acceptances,
)


async def get_valued_acceptance(
    ctx: RunContext[ToolDeps], valued_acceptance_id: UUID
) -> dict[str, Any]:
    return await read(
        ctx, GET_VALUED_ACCEPTANCE, path={"acceptanceId": valued_acceptance_id}
    )


GET_VALUED_ACCEPTANCE = ToolSpec(
    "get_valued_acceptance",
    "Read one valued acceptance with its lines and amounts.",
    "GetValuedAcceptanceDetail",
    "/api/workspaces/{tenantId}/entities/{entityId}/receiving/acceptances/{acceptanceId}",
    ("valued_acceptance_id",),
    {},
    frozenset({"receiving.read", "receiving.accept", "inventory.read"}),
    ACCEPTANCE_HEADER
    | {
        "lines": scalar(
            "lineNumber",
            "itemId",
            "itemCode",
            "itemName",
            "baseUomCode",
            "acceptedBaseQuantity",
            "unitPriceBaseSnapshot",
            "acceptedLineAmount",
        )
    },
    citation_type="VALUED_ACCEPTANCE",
    citation_id="valuedAcceptanceId",
    citation_number=("acceptanceNumber",),
    citation_label=("supplierName",),
    area="valued acceptances",
    function=get_valued_acceptance,
)

SPECS = (
    LIST_GOODS_RECEIPTS,
    GET_GOODS_RECEIPT,
    LIST_VALUED_ACCEPTANCES,
    GET_VALUED_ACCEPTANCE,
)
