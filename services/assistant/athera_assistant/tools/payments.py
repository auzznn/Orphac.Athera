from typing import Any
from uuid import UUID

from pydantic_ai import RunContext

from athera_assistant.tools.deps import ToolDeps
from athera_assistant.tools.runtime import project, read
from athera_assistant.tools.spec import ToolSpec, scalar

PERMISSIONS = frozenset(
    {
        "ap.read",
        "ap.manage",
        "ap.approve",
        "ap.post",
        "finance.read",
        "finance.config.manage",
        "finance.journal.post",
    }
)

PAYMENT = scalar(
    "supplierPaymentId",
    "draftCode",
    "paymentNumber",
    "bankAccountCode",
    "bankName",
    "supplierCode",
    "supplierLegalName",
    "currencyCode",
    "paymentMethod",
    "paymentDate",
    "totalAllocatedAmount",
    "reconciledAmount",
    "remainingClearingAmount",
    "status",
)
OPEN_PAYABLE = scalar(
    "payableItemId",
    "payableNumber",
    "billNumber",
    "supplierCode",
    "supplierLegalName",
    "dueDate",
    "netPayableAmount",
    "remainingOpenAmount",
    "paymentBlockStatus",
)
STATEMENT = scalar(
    "bankStatementId",
    "statementNumber",
    "bankAccountCode",
    "statementDate",
    "closingBalance",
    "lineCount",
)


def shape_overview(payload: dict[str, Any], _: dict[str, Any]) -> dict[str, Any]:
    out: dict[str, Any] = {}
    if "reconciledTotal" in payload:
        out["reconciledTotal"] = payload["reconciledTotal"]
    citation_rows: list[dict[str, Any]] = []
    for key, cap, projection in (
        ("payments", 25, PAYMENT),
        ("openPayables", 25, OPEN_PAYABLE),
        ("bankStatements", 10, STATEMENT),
    ):
        rows = payload.get(key, [])
        if not isinstance(rows, list):
            rows = []
        cut = rows[:cap]
        if key == "payments":
            citation_rows.extend(r for r in cut if isinstance(r, dict))
        out[key] = {
            "items": project(cut, projection),
            "total": len(rows),
            "truncated": len(rows) > len(cut),
        }
    out["_citation_rows"] = citation_rows
    return out


async def get_payments_overview(ctx: RunContext[ToolDeps]) -> dict[str, Any]:
    return await read(ctx, GET_PAYMENTS_OVERVIEW)


GET_PAYMENTS_OVERVIEW = ToolSpec(
    "get_payments_overview",
    "Supplier payments, payables open for payment and bank statements with their reconciliation state.",
    "GetPaymentsOverview",
    "/api/workspaces/{tenantId}/entities/{entityId}/payments/overview",
    (),
    {},
    PERMISSIONS,
    {
        "payments": PAYMENT,
        "openPayables": OPEN_PAYABLE,
        "bankStatements": STATEMENT,
        "reconciledTotal": True,
    },
    citation_type="SUPPLIER_PAYMENT",
    citation_id="supplierPaymentId",
    citation_number=("paymentNumber", "draftCode"),
    citation_label=("supplierLegalName",),
    area="payments and bank",
    function=get_payments_overview,
    shape=shape_overview,
    shape_final=True,
    number_keys=("paymentNumber", "draftCode"),
)

ALLOCATION = scalar(
    "lineNumber",
    "payableNumber",
    "supplierInvoiceNumber",
    "payableOpenBeforeAmount",
    "allocatedAmount",
    "payableRemainingAfterAmount",
)
INSTRUCTION = scalar(
    "instructionNumber",
    "formatCode",
    "simulationOnly",
    "totalAmount",
    "currencyCode",
    "generatedAtUtc",
)
MATCH = scalar(
    "matchNumber",
    "statementNumber",
    "bankReference",
    "postingDate",
    "matchedAmount",
    "status",
)
PAYMENT_DETAIL = scalar(
    "supplierPaymentId",
    "draftCode",
    "paymentNumber",
    "bankAccountCode",
    "bankName",
    "supplierCode",
    "supplierLegalName",
    "currencyCode",
    "paymentMethod",
    "paymentDate",
    "totalAllocatedAmount",
    "reconciledAmount",
    "remainingClearingAmount",
    "status",
    "releaseJournalNumber",
    "notes",
)


def shape_payment_detail(payload: dict[str, Any], _: dict[str, Any]) -> dict[str, Any]:
    payment = payload.get("payment")
    if isinstance(payment, dict):
        return dict(payload) | {
            "supplierPaymentId": payment.get("supplierPaymentId"),
            "paymentNumber": payment.get("paymentNumber"),
            "draftCode": payment.get("draftCode"),
            "supplierLegalName": payment.get("supplierLegalName"),
        }
    return payload


async def get_supplier_payment(
    ctx: RunContext[ToolDeps], payment_id: UUID
) -> dict[str, Any]:
    return await read(ctx, GET_SUPPLIER_PAYMENT, path={"paymentId": payment_id})


GET_SUPPLIER_PAYMENT = ToolSpec(
    "get_supplier_payment",
    "Read one supplier payment with its allocations, instructions and bank matches.",
    "GetSupplierPaymentDetail",
    "/api/workspaces/{tenantId}/entities/{entityId}/payments/{paymentId}",
    ("payment_id",),
    {},
    PERMISSIONS,
    {
        "payment": PAYMENT_DETAIL,
        "allocations": ALLOCATION,
        "instructions": INSTRUCTION,
        "matches": MATCH,
    },
    citation_type="SUPPLIER_PAYMENT",
    citation_id="supplierPaymentId",
    citation_number=("paymentNumber", "draftCode"),
    citation_label=("supplierLegalName",),
    area="payments and bank",
    function=get_supplier_payment,
    shape=shape_payment_detail,
    number_keys=("paymentNumber", "draftCode"),
)

SPECS = (GET_PAYMENTS_OVERVIEW, GET_SUPPLIER_PAYMENT)
