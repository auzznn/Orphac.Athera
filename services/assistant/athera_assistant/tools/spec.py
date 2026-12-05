from collections.abc import Callable
from dataclasses import dataclass
from typing import Any


@dataclass(frozen=True)
class ToolSpec:
    name: str
    description: str
    endpoint_name: str
    path_template: str
    arguments: tuple[str, ...]
    query_map: dict[str, str]
    permissions: frozenset[str]
    projection: dict[str, Any]
    list_key: str | None = None
    cap: int | None = None
    citation_type: str | None = None
    citation_id: str | None = None
    citation_number: tuple[str, ...] = ()
    citation_label: tuple[str, ...] = ()
    function: Any = None
    shape: Callable[[dict[str, Any], dict[str, Any]], dict[str, Any]] | None = None
    shape_final: bool = False
    number_keys: tuple[str, ...] = ()
    argument_values: dict[str, frozenset[str]] | None = None
    pass_through: tuple[str, ...] = ()
    area: str = ""


def scalar(*names: str) -> dict[str, Any]:
    return {name: True for name in names}


PARTNER_HEADER = scalar(
    "partnerId",
    "partnerCode",
    "legalName",
    "displayName",
    "isSupplier",
    "isCustomer",
    "taxRegistrationNpwp",
    "taxPkpStatus",
    "entityScopeMode",
    "status",
    "effectiveSupplierEligible",
    "effectiveCustomerEligible",
)
ITEM_HEADER = scalar(
    "itemId",
    "itemCode",
    "name",
    "itemKind",
    "lotTrackingPolicy",
    "baseUomCode",
    "basePrecisionScale",
    "defaultPurchaseUomCode",
    "defaultSalesUomCode",
    "status",
    "effectivePurchaseAllowed",
    "effectiveSalesAllowed",
)
PO_HEADER = scalar(
    "purchaseOrderId",
    "draftCode",
    "poNumber",
    "status",
    "receivingProgress",
    "supplierPartnerId",
    "supplierCode",
    "supplierName",
    "currencyCode",
    "orderDate",
    "expectedDeliveryDate",
    "currentApprovedRevisionNumber",
    "latestRevisionNumber",
    "hasOpenRevision",
    "currentGrandTotalAmount",
    "currentOrderedBaseQuantity",
    "acceptedBaseQuantityTotal",
    "remainingOpenBaseQuantity",
    "updatedAtUtc",
)
SO_HEADER = scalar(
    "salesOrderId",
    "draftCode",
    "soNumber",
    "status",
    "fulfillmentProgress",
    "customerPartnerId",
    "customerCode",
    "customerName",
    "currencyCode",
    "orderDate",
    "requestedDeliveryDate",
    "customerReference",
    "currentApprovedRevisionNumber",
    "latestRevisionNumber",
    "hasOpenRevision",
    "currentGrandTotalAmount",
    "currentOrderedBaseQuantity",
    "totalReservedBaseQuantity",
    "totalDispatchedBaseQuantity",
    "totalBilledBaseQuantity",
    "updatedAtUtc",
)
PO_LINE = scalar(
    "lineNumber",
    "itemId",
    "itemCodeSnapshot",
    "itemNameSnapshot",
    "orderedUomCodeSnapshot",
    "orderedQuantity",
    "orderedBaseQuantity",
    "baseUomCodeSnapshot",
    "unitPrice",
    "lineSubtotalAmount",
    "taxCodeSnapshot",
    "taxRatePercentSnapshot",
    "taxAmount",
)
PO_DETAIL_HEADER = scalar(
    "purchaseOrderId",
    "draftCode",
    "poNumber",
    "status",
    "receivingProgress",
    "supplierPartnerId",
    "supplierCode",
    "supplierName",
    "currencyCode",
    "orderDate",
    "expectedDeliveryDate",
    "currentApprovedRevisionNumber",
    "latestRevisionNumber",
    "approvedOrderedBaseQuantity",
    "acceptedBaseQuantityTotal",
    "remainingOpenBaseQuantity",
    "updatedAtUtc",
)
SO_DETAIL_HEADER = scalar(
    "salesOrderId",
    "draftCode",
    "soNumber",
    "status",
    "fulfillmentProgress",
    "customerPartnerId",
    "customerCode",
    "customerName",
    "currencyCode",
    "orderDate",
    "requestedDeliveryDate",
    "customerReference",
    "currentApprovedRevisionNumber",
    "latestRevisionNumber",
    "approvedOrderedBaseQuantity",
    "totalReservedBaseQuantity",
    "totalDispatchedBaseQuantity",
    "totalBilledBaseQuantity",
    "updatedAtUtc",
)
SO_LINE = scalar(
    "lineNumber",
    "itemId",
    "itemCodeSnapshot",
    "itemNameSnapshot",
    "orderedUomCodeSnapshot",
    "orderedQuantity",
    "orderedBaseQuantity",
    "reservedBaseQuantity",
    "dispatchedBaseQuantity",
    "billedBaseQuantity",
    "baseUomCodeSnapshot",
    "unitPrice",
    "lineSubtotalAmount",
    "taxCodeSnapshot",
    "taxRatePercentSnapshot",
    "taxAmount",
)
GR_LINE = scalar(
    "lineNumber",
    "poLineId",
    "itemId",
    "itemCodeSnapshot",
    "itemNameSnapshot",
    "receivedUomCodeSnapshot",
    "baseUomCodeSnapshot",
    "poOrderedBaseQuantitySnapshot",
    "physicallyDeliveredQuantity",
    "physicallyDeliveredBaseQuantity",
    "pendingCheckBaseQuantity",
    "dockHeldBaseQuantity",
    "dockReleasedBaseQuantity",
    "dockRejectedBaseQuantity",
    "valuedAcceptedBaseQuantity",
    "unresolvedCustodyBaseQuantity",
    "overdeliveryExcessBaseQuantity",
    "custodyStatus",
    "discrepancyReasonCode",
)
