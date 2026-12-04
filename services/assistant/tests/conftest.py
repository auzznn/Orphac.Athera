import os
import uuid

import pytest

os.environ.setdefault("PYDANTIC_AI_NO_BANNER", "1")

from athera_assistant.settings import Settings

SERVICE_KEY = "test-service-key-0123456789abcdef"
TENANT = uuid.uuid4()
ENTITY = uuid.uuid4()
PO_ID = uuid.uuid4()
RECEIPT_ID = uuid.uuid4()
ITEM_ID = uuid.uuid4()


@pytest.fixture
def settings() -> Settings:
    return Settings(
        service_key=SERVICE_KEY,
        model_base_url="http://localhost/v1",
        model_name="fake-model",
        max_steps=12,
        run_timeout_seconds=10,
    )


def run_payload(**overrides):
    payload = {
        "runId": str(uuid.uuid4()),
        "runToken": "unit-test-run-token",
        "tenantId": str(TENANT),
        "entityId": str(ENTITY),
        "locale": "en-US",
        "message": "open purchase order X and the progress of its items",
        "context": None,
        "history": [],
        "permissions": ["procurement.read", "receiving.read", "inventory.read"],
        "readableEndpoints": [
            "GetEntityWorkspaceDetail",
            "ListPurchaseOrders",
            "GetPurchaseOrderDetail",
            "ListGoodsReceipts",
            "GetGoodsReceiptDetail",
            "GetItemStockDetail",
        ],
    }
    payload.update(overrides)
    return payload


def workspace_response():
    return {
        "entity": {
            "legalEntityId": str(ENTITY),
            "code": "ENT",
            "name": "Demo Entity",
            "functionalCurrencyCode": "IDR",
            "timeZoneId": "Asia/Jakarta",
        }
    }


def po_row(number="PO-2026-0001"):
    return {
        "purchaseOrderId": str(PO_ID),
        "draftCode": "DPO-1",
        "poNumber": number,
        "status": "APPROVED",
        "receivingProgress": "PARTIALLY_RECEIVED",
        "supplierPartnerId": str(uuid.uuid4()),
        "supplierCode": "SUP",
        "supplierName": "Supplier One",
        "currencyCode": "IDR",
        "orderDate": "2026-01-01",
        "expectedDeliveryDate": "2026-01-10",
        "currentApprovedRevisionNumber": 1,
        "latestRevisionNumber": 1,
        "hasOpenRevision": False,
        "currentGrandTotalAmount": 1250.50,
        "currentOrderedBaseQuantity": 2.5,
        "acceptedBaseQuantityTotal": 1.25,
        "remainingOpenBaseQuantity": 1.25,
        "updatedAtUtc": "2026-01-02T00:00:00Z",
    }


def po_detail():
    row = po_row()
    row.update(
        {
            "approvedOrderedBaseQuantity": 2.5,
            "revisions": [
                {
                    "revisionNumber": 1,
                    "status": "APPROVED",
                    "lines": [
                        {
                            "lineNumber": 1,
                            "itemId": str(ITEM_ID),
                            "itemCodeSnapshot": "ITEM-1",
                            "itemNameSnapshot": "Steel",
                            "orderedUomCodeSnapshot": "KG",
                            "orderedQuantity": 2.5,
                            "orderedBaseQuantity": 2.5,
                            "baseUomCodeSnapshot": "KG",
                            "unitPrice": 500.20,
                            "lineSubtotalAmount": 1250.50,
                            "taxCodeSnapshot": "PPN",
                            "taxRatePercentSnapshot": 11.0,
                            "taxAmount": 137.55,
                        }
                    ],
                }
            ],
        }
    )
    return row


def receipt_row():
    return {
        "goodsReceiptId": str(RECEIPT_ID),
        "receiptNumber": "GR-2026-0001",
        "purchaseOrderId": str(PO_ID),
        "poNumberSnapshot": "PO-2026-0001",
        "supplierCodeSnapshot": "SUP",
        "supplierLegalNameSnapshot": "Supplier One",
        "supplierDeliveryNoteNumber": "DN-1",
        "receivedDate": "2026-01-03",
        "status": "COMPLETED",
        "totalDeliveredBaseQuantity": 1.25,
        "totalRejectedBaseQuantity": 0.0,
        "totalValuedAcceptedBaseQuantity": 1.25,
        "totalUnresolvedCustodyBaseQuantity": 0.0,
        "totalHeldBaseQuantity": 0.0,
    }


def receipt_detail():
    row = receipt_row()
    row.update(
        {
            "totalReleasedBaseQuantity": 1.25,
            "lines": [
                {
                    "lineNumber": 1,
                    "poLineId": str(uuid.uuid4()),
                    "itemId": str(ITEM_ID),
                    "itemCodeSnapshot": "ITEM-1",
                    "itemNameSnapshot": "Steel",
                    "receivedUomCodeSnapshot": "KG",
                    "baseUomCodeSnapshot": "KG",
                    "poOrderedBaseQuantitySnapshot": 2.5,
                    "physicallyDeliveredQuantity": 1.25,
                    "physicallyDeliveredBaseQuantity": 1.25,
                    "pendingCheckBaseQuantity": 0.0,
                    "dockHeldBaseQuantity": 0.0,
                    "dockReleasedBaseQuantity": 1.25,
                    "dockRejectedBaseQuantity": 0.0,
                    "valuedAcceptedBaseQuantity": 1.25,
                    "unresolvedCustodyBaseQuantity": 0.0,
                    "overdeliveryExcessBaseQuantity": 0.0,
                    "custodyStatus": "RELEASED",
                    "discrepancyReasonCode": None,
                }
            ],
            "valuedAcceptances": [],
        }
    )
    return row


def stock_detail():
    return {
        "itemId": str(ITEM_ID),
        "itemCode": "ITEM-1",
        "itemName": "Steel",
        "baseUomCode": "KG",
        "currencyCode": "IDR",
        "carryingValueAmount": 625.25,
        "movingAverageUnitCost": 500.20,
        "locationBalances": [
            {
                "warehouseCode": "WH",
                "locationCode": "STO",
                "locationName": "Storage",
                "stockStatus": "UNRESTRICTED",
                "lotNumber": None,
                "onHandBaseQuantity": 1.25,
                "reservedBaseQuantity": 0.0,
                "availableBaseQuantity": 1.25,
            }
        ],
        "reservations": [],
    }
