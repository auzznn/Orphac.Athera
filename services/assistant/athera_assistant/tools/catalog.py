from typing import Any
from uuid import UUID

from pydantic_ai import RunContext

from athera_assistant.tools.deps import ToolDeps
from athera_assistant.tools.runtime import read
from athera_assistant.tools.spec import ITEM_HEADER, ToolSpec, scalar


async def search_items(
    ctx: RunContext[ToolDeps], query: str | None = None, item_kind: str | None = None
) -> dict[str, Any]:
    return await read(ctx, SEARCH_ITEMS, query={"query": query, "item_kind": item_kind})


SEARCH_ITEMS = ToolSpec(
    "search_items",
    "Find catalogue items by name or code.",
    "ListCatalogItems",
    "/api/workspaces/{tenantId}/entities/{entityId}/catalog/items",
    ("query", "item_kind"),
    {"query": "q", "item_kind": "itemKind"},
    frozenset({"catalog.read", "catalog.manage"}),
    ITEM_HEADER | scalar("updatedAtUtc"),
    "items",
    20,
    "ITEM",
    "itemId",
    ("itemCode",),
    ("name",),
    area="catalogue",
    function=search_items,
    argument_values={"item_kind": frozenset({"STOCKED_GOOD", "NON_STOCK_SERVICE"})},
)


async def get_item(ctx: RunContext[ToolDeps], item_id: UUID) -> dict[str, Any]:
    return await read(ctx, GET_ITEM, path={"itemId": item_id})


GET_ITEM = ToolSpec(
    "get_item",
    "Read one catalogue item: units, conversions, costing method.",
    "GetCatalogItemDetail",
    "/api/workspaces/{tenantId}/entities/{entityId}/catalog/items/{itemId}",
    ("item_id",),
    {},
    frozenset({"catalog.read", "catalog.manage"}),
    ITEM_HEADER
    | {
        "currentEntityPolicy": scalar("purchaseAllowed", "salesAllowed", "notes"),
        "conversions": scalar(
            "uomCode", "uomName", "quantityPrecisionScale", "factorToBase", "status"
        ),
        "costingMethod": True,
        "costingMethodLocked": True,
    },
    citation_type="ITEM",
    citation_id="itemId",
    citation_number=("itemCode",),
    citation_label=("name",),
    area="catalogue",
    function=get_item,
)

SPECS = (SEARCH_ITEMS, GET_ITEM)
