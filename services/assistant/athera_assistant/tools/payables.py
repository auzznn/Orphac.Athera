from typing import Any
from uuid import UUID

from pydantic_ai import RunContext

from athera_assistant.tools.deps import ToolDeps
from athera_assistant.tools.runtime import read
from athera_assistant.tools.spec import ToolSpec, scalar

PERMISSIONS = frozenset({"ap.read", "ap.manage", "ap.approve", "ap.post"})

BILL = scalar(
    "supplierBillId",
    "draftCode",
    "billNumber",
    "billType",
    "poNumber",
    "supplierCode",
    "supplierLegalName",
    "supplierInvoiceNumber",
    "invoiceDate",
    "dueDate",
    "currencyCode",
    "declaredGrossAmount",
    "netPayableAmount",
    "status",
    "matchStatus",
    "paymentBlockStatus",
)
PAYABLE = scalar(
    "payableItemId",
    "payableNumber",
    "billNumber",
    "supplierCode",
    "supplierLegalName",
    "postingDate",
    "dueDate",
    "netPayableAmount",
    "paidAmount",
    "remainingOpenAmount",
    "status",
    "paymentBlockStatus",
)
TOTALS = scalar(
    "openGrniBalanceIdr",
    "openPayableTotalIdr",
    "blockedPayableCount",
    "pendingApprovalBillCount",
)


def shape_overview(payload: dict[str, Any], _: dict[str, Any]) -> dict[str, Any]:
    out: dict[str, Any] = {k: payload[k] for k in TOTALS if k in payload}
    citation_rows: list[dict[str, Any]] = []
    for key, cap in (("bills", 25), ("payables", 25)):
        rows = payload.get(key, [])
        if not isinstance(rows, list):
            rows = []
        cut = rows[:cap]
        if key == "bills":
            citation_rows.extend(r for r in cut if isinstance(r, dict))
        projection = BILL if key == "bills" else PAYABLE
        from athera_assistant.tools.runtime import project

        out[key] = {
            "items": project(cut, projection),
            "total": len(rows),
            "truncated": len(rows) > len(cut),
        }
    out["_citation_rows"] = citation_rows
    return out


async def get_payables_overview(ctx: RunContext[ToolDeps]) -> dict[str, Any]:
    return await read(ctx, GET_PAYABLES_OVERVIEW)


GET_PAYABLES_OVERVIEW = ToolSpec(
    "get_payables_overview",
    "Supplier bills and open payables: totals, bills awaiting approval, blocked payables.",
    "GetPayablesOverview",
    "/api/workspaces/{tenantId}/entities/{entityId}/payables/overview",
    (),
    {},
    PERMISSIONS,
    {"bills": BILL, "payables": PAYABLE} | TOTALS,
    citation_type="SUPPLIER_BILL",
    citation_id="supplierBillId",
    citation_number=("billNumber", "draftCode"),
    citation_label=("supplierLegalName",),
    area="supplier bills",
    function=get_payables_overview,
    shape=shape_overview,
    shape_final=True,
    number_keys=("billNumber", "draftCode"),
)

BILL_DETAIL = scalar(
    "supplierBillId",
    "draftCode",
    "billNumber",
    "billType",
    "poNumber",
    "supplierCode",
    "supplierLegalName",
    "supplierInvoiceNumber",
    "invoiceDate",
    "dueDate",
    "currencyCode",
    "declaredGrossAmount",
    "ppnTaxTotal",
    "withholdingTaxTotal",
    "netPayableAmount",
    "status",
    "matchStatus",
    "paymentBlockStatus",
    "postedJournalNumber",
)
BILL_LINE = scalar(
    "lineNumber",
    "itemCode",
    "itemName",
    "baseUomCode",
    "billedBaseQuantity",
    "invoiceUnitPriceBase",
    "lineNetAmount",
    "ppnTaxAmount",
    "withholdingTaxAmount",
    "dqOutcome",
    "ppOutcome",
)
EVALUATION = scalar(
    "evaluationStage",
    "dqOutcome",
    "ppOutcome",
    "bdOutcome",
    "overallMatchStatus",
    "isPostingBlocked",
    "requiresApproval",
    "requiresPaymentBlock",
    "blockingReasons",
    "evaluatedAtUtc",
)


async def get_supplier_bill(
    ctx: RunContext[ToolDeps], supplier_bill_id: UUID
) -> dict[str, Any]:
    return await read(ctx, GET_SUPPLIER_BILL, path={"billId": supplier_bill_id})


def shape_bill_detail(payload: dict[str, Any], _: dict[str, Any]) -> dict[str, Any]:
    bill = payload.get("bill")
    if isinstance(bill, dict):
        return dict(payload) | {
            "supplierBillId": bill.get("supplierBillId"),
            "billNumber": bill.get("billNumber"),
            "draftCode": bill.get("draftCode"),
            "supplierLegalName": bill.get("supplierLegalName"),
        }
    return payload


GET_SUPPLIER_BILL = ToolSpec(
    "get_supplier_bill",
    "Read one supplier bill with its lines, match results against the order and receipt, and its payable.",
    "GetSupplierBillDetail",
    "/api/workspaces/{tenantId}/entities/{entityId}/payables/bills/{billId}",
    ("supplier_bill_id",),
    {},
    PERMISSIONS,
    {
        "bill": BILL_DETAIL,
        "lines": BILL_LINE,
        "evaluations": EVALUATION,
        "payableItem": True,
    },
    citation_type="SUPPLIER_BILL",
    citation_id="supplierBillId",
    citation_number=("billNumber", "draftCode"),
    citation_label=("supplierLegalName",),
    area="supplier bills",
    function=get_supplier_bill,
    shape=shape_bill_detail,
    number_keys=("billNumber", "draftCode"),
)

SPECS = (GET_PAYABLES_OVERVIEW, GET_SUPPLIER_BILL)
