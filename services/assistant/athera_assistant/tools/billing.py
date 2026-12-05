from typing import Any
from uuid import UUID

from pydantic_ai import RunContext

from athera_assistant.tools.deps import ToolDeps
from athera_assistant.tools.runtime import project, read
from athera_assistant.tools.spec import ToolSpec, scalar

PERMISSIONS = frozenset(
    {
        "finance.read",
        "finance.journal.post",
        "sales.read",
        "sales.manage",
        "sales.approve",
    }
)

INVOICE = scalar(
    "invoiceId",
    "invoiceNumber",
    "documentType",
    "salesOrderNumber",
    "customerCode",
    "customerName",
    "invoiceDate",
    "dueDate",
    "currencyCode",
    "status",
    "subtotalAmount",
    "taxAmount",
    "grandTotalAmount",
)
BILLABLE = scalar(
    "shipmentNumber",
    "dispatchDate",
    "salesOrderNumber",
    "customerName",
    "itemCode",
    "itemName",
    "remainingBillableBaseQuantity",
    "unitPricePerBase",
)
STATS = scalar(
    "unbilledDispatchedBaseQty",
    "openDraftInvoicesCount",
    "postedRevenueNetTotal",
    "openReceivablesTotal",
)


def shape_overview(payload: dict[str, Any], _: dict[str, Any]) -> dict[str, Any]:
    stats = payload.get("stats")
    out: dict[str, Any] = {}
    if isinstance(stats, dict):
        out["stats"] = project(stats, STATS)
    citation_rows: list[dict[str, Any]] = []
    for key, cap, projection in (
        ("invoices", 25, INVOICE),
        ("billableShipmentLines", 25, BILLABLE),
    ):
        rows = payload.get(key, [])
        if not isinstance(rows, list):
            rows = []
        cut = rows[:cap]
        if key == "invoices":
            citation_rows.extend(r for r in cut if isinstance(r, dict))
        out[key] = {
            "items": project(cut, projection),
            "total": len(rows),
            "truncated": len(rows) > len(cut),
        }
    out["_citation_rows"] = citation_rows
    return out


async def get_billing_overview(ctx: RunContext[ToolDeps]) -> dict[str, Any]:
    return await read(ctx, GET_BILLING_OVERVIEW)


GET_BILLING_OVERVIEW = ToolSpec(
    "get_billing_overview",
    "Customer invoices, shipment lines not yet invoiced, and billing totals.",
    "GetBillingOverview",
    "/api/workspaces/{tenantId}/entities/{entityId}/billing/overview",
    (),
    {},
    PERMISSIONS,
    {
        "stats": STATS,
        "invoices": INVOICE,
        "billableShipmentLines": BILLABLE,
    },
    citation_type="CUSTOMER_INVOICE",
    citation_id="invoiceId",
    citation_number=("invoiceNumber",),
    citation_label=("customerName",),
    area="customer invoices",
    function=get_billing_overview,
    shape=shape_overview,
    shape_final=True,
    number_keys=("invoiceNumber",),
)

INVOICE_LINE = scalar(
    "lineNumber",
    "itemCode",
    "itemName",
    "baseUomCode",
    "billedBaseQuantity",
    "unitPrice",
    "lineSubtotalAmount",
    "taxRatePercent",
    "lineTaxAmount",
    "lineTotalAmount",
)
INVOICE_DETAIL = scalar(
    "invoiceId",
    "invoiceNumber",
    "documentType",
    "salesOrderNumber",
    "customerCode",
    "customerName",
    "customerNpwp",
    "invoiceDate",
    "dueDate",
    "currencyCode",
    "status",
    "subtotalAmount",
    "taxAmount",
    "grandTotalAmount",
    "taxCodeSnapshot",
    "taxRatePercentSnapshot",
    "notes",
)


async def get_customer_invoice(
    ctx: RunContext[ToolDeps], invoice_id: UUID
) -> dict[str, Any]:
    return await read(ctx, GET_CUSTOMER_INVOICE, path={"invoiceId": invoice_id})


GET_CUSTOMER_INVOICE = ToolSpec(
    "get_customer_invoice",
    "Read one customer invoice or credit note with its lines.",
    "GetCustomerInvoice",
    "/api/workspaces/{tenantId}/entities/{entityId}/billing/invoices/{invoiceId}",
    ("invoice_id",),
    {},
    PERMISSIONS,
    INVOICE_DETAIL | {"lines": INVOICE_LINE},
    citation_type="CUSTOMER_INVOICE",
    citation_id="invoiceId",
    citation_number=("invoiceNumber",),
    citation_label=("customerName",),
    area="customer invoices",
    function=get_customer_invoice,
    number_keys=("invoiceNumber",),
)

SPECS = (GET_BILLING_OVERVIEW, GET_CUSTOMER_INVOICE)
