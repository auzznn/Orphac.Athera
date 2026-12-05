from decimal import Decimal
from typing import Any
from uuid import UUID

from pydantic_ai import RunContext

from athera_assistant.tools.deps import ToolDeps
from athera_assistant.tools.runtime import read
from athera_assistant.tools.spec import ToolSpec, scalar

STOCK_STATUSES = frozenset({"UNRESTRICTED", "QUALITY_INSPECTION", "BLOCKED"})
INVENTORY_PERMISSIONS = frozenset(
    {"inventory.read", "inventory.manage", "quality.inspect"}
)

STOCK_POSITION = scalar(
    "itemId",
    "itemCode",
    "itemName",
    "baseUomCode",
    "currencyCode",
    "unrestrictedBaseQuantity",
    "qualityInspectionBaseQuantity",
    "blockedBaseQuantity",
    "reservedBaseQuantity",
    "totalValuedOnHandBaseQuantity",
    "availableBaseQuantity",
    "carryingValueAmount",
    "movingAverageUnitCost",
    "poolStatus",
)
ITEM_STOCK_PROJECTION = scalar(
    "itemId",
    "itemCode",
    "itemName",
    "baseUomCode",
    "currencyCode",
    "carryingValueAmount",
    "movingAverageUnitCost",
) | {
    "reconciliation": scalar(
        "positionOnHandTotal",
        "positionUnrestricted",
        "positionQualityInspection",
        "positionBlocked",
        "positionReserved",
        "positionAvailable",
        "activeReservationsRemaining",
    ),
    "locationBalances": scalar(
        "warehouseCode",
        "locationCode",
        "locationName",
        "stockStatus",
        "lotNumber",
        "onHandBaseQuantity",
        "reservedBaseQuantity",
        "availableBaseQuantity",
    ),
    "reservations": scalar(
        "reservationNumber",
        "sourceDocumentNumber",
        "remainingReservedBaseQuantity",
        "status",
        "expiresAtUtc",
    ),
}
LEDGER_PROJECTION = scalar(
    "itemId",
    "itemCode",
    "itemName",
    "baseUomCode",
    "currencyCode",
    "currentValuedBaseQuantity",
    "currentCarryingValueAmount",
    "currentMovingAverageUnitCost",
    "unrestrictedBaseQuantity",
    "qualityInspectionBaseQuantity",
    "blockedBaseQuantity",
    "availableBaseQuantity",
) | {
    "entries": scalar(
        "postingDate",
        "entryType",
        "sourceDocumentNumber",
        "quantityDelta",
        "unitCostApplied",
        "valueDelta",
        "newPoolBaseQuantity",
        "newPoolCarryingValue",
        "newMovingAverageCost",
    )
}


def positive_decimal(value: Any) -> bool:
    try:
        return Decimal(str(value or "0")) > 0
    except ArithmeticError:
        return False


def shape_stock_overview(payload: dict[str, Any], _: dict[str, Any]) -> dict[str, Any]:
    rows = payload.get("positions", [])
    if not isinstance(rows, list):
        rows = []
    return dict(payload) | {"positions": rows[:25], "totalCount": len(rows)}


def shape_item_stock(payload: dict[str, Any], _: dict[str, Any]) -> dict[str, Any]:
    out = dict(payload)
    balances = out.get("locationBalances", [])
    if isinstance(balances, list):
        out["locationBalances"] = balances[:50]
    reservations = out.get("reservations", [])
    if isinstance(reservations, list):
        out["reservations"] = [
            row
            for row in reservations
            if isinstance(row, dict)
            and row.get("status") in {"ACTIVE", "PARTIALLY_CONSUMED"}
            and positive_decimal(row.get("remainingReservedBaseQuantity"))
        ][:25]
    return out


def shape_valuation_ledger(
    payload: dict[str, Any], _: dict[str, Any]
) -> dict[str, Any]:
    entries = payload.get("entries", [])
    if isinstance(entries, list):
        return dict(payload) | {"entries": entries[-25:]}
    return payload


async def get_stock_overview(
    ctx: RunContext[ToolDeps],
    search: str | None = None,
    stock_status: str | None = None,
) -> dict[str, Any]:
    return await read(
        ctx, GET_STOCK_OVERVIEW, query={"search": search, "stock_status": stock_status}
    )


GET_STOCK_OVERVIEW = ToolSpec(
    "get_stock_overview",
    "Stock on hand, reserved and available per item, optionally filtered by item text or stock status.",
    "GetInventoryOverview",
    "/api/workspaces/{tenantId}/entities/{entityId}/inventory/overview",
    ("search", "stock_status"),
    {"search": "search", "stock_status": "stockStatus"},
    INVENTORY_PERMISSIONS,
    STOCK_POSITION,
    "positions",
    25,
    "ITEM",
    "itemId",
    ("itemCode",),
    ("itemName",),
    area="stock",
    function=get_stock_overview,
    shape=shape_stock_overview,
    argument_values={"stock_status": STOCK_STATUSES},
    pass_through=(
        "totalStockedItemsWithBalance",
        "totalCarryingValueIdr",
        "totalOpenGrniAccrualIdr",
        "restrictedStockItemCount",
    ),
)


async def get_item_stock(ctx: RunContext[ToolDeps], item_id: UUID) -> dict[str, Any]:
    return await read(ctx, GET_ITEM_STOCK, path={"itemId": item_id})


GET_ITEM_STOCK = ToolSpec(
    "get_item_stock",
    "Stock of one item by location and lot, with its open reservations.",
    "GetItemStockDetail",
    "/api/workspaces/{tenantId}/entities/{entityId}/inventory/items/{itemId}/detail",
    ("item_id",),
    {},
    INVENTORY_PERMISSIONS,
    ITEM_STOCK_PROJECTION,
    citation_type="ITEM",
    citation_id="itemId",
    citation_number=("itemCode",),
    citation_label=("itemName",),
    area="stock",
    function=get_item_stock,
    shape=shape_item_stock,
)


async def get_item_valuation_ledger(
    ctx: RunContext[ToolDeps], item_id: UUID
) -> dict[str, Any]:
    return await read(ctx, GET_ITEM_VALUATION_LEDGER, path={"itemId": item_id})


GET_ITEM_VALUATION_LEDGER = ToolSpec(
    "get_item_valuation_ledger",
    "Recent valuation entries of one item (quantity and value movements).",
    "GetItemValuationLedger",
    "/api/workspaces/{tenantId}/entities/{entityId}/inventory/items/{itemId}/ledger",
    ("item_id",),
    {},
    INVENTORY_PERMISSIONS,
    LEDGER_PROJECTION,
    citation_type="ITEM",
    citation_id="itemId",
    citation_number=("itemCode",),
    citation_label=("itemName",),
    area="stock",
    function=get_item_valuation_ledger,
    shape=shape_valuation_ledger,
)

SPECS = (GET_STOCK_OVERVIEW, GET_ITEM_STOCK, GET_ITEM_VALUATION_LEDGER)
