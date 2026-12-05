import difflib
import re
from decimal import Decimal
from typing import Any

from athera_assistant.extraction import ExtractedPage
from athera_assistant.fields import (
    normalize_currency,
    parse_date,
    parse_payment_terms_days,
)
from athera_assistant.numbers import TOLERANCE, DocumentNumberParser

_LEGAL_FORMS = re.compile(r"\b(pt|cv|tbk)\b")
_PUNCT = re.compile(r"[^\w\s]")
_SPACES = re.compile(r"\s+")


def normalize_name(name: str) -> str:
    lowered = name.lower()
    lowered = _PUNCT.sub(" ", lowered)
    lowered = _LEGAL_FORMS.sub(" ", lowered)
    return _SPACES.sub(" ", lowered).strip()


def similarity(left: str, right: str) -> float:
    return difflib.SequenceMatcher(
        None, normalize_name(left), normalize_name(right)
    ).ratio()


def _str(value: Any) -> str | None:
    return str(value) if value is not None else None


def build_proposal(
    *,
    merged: ExtractedPage,
    reference: dict[str, Any],
    entity_name: str,
    currency_code: str,
    attachment_id: str,
    file_name: str,
    page_count: int,
    methods: list[str],
    extra_warnings: list[str],
    line_pages: list[int] | None = None,
) -> dict[str, Any]:
    customers = reference.get("customers") or []
    items = reference.get("items") or []

    warnings: list[str] = []

    # Customer
    customer_partner_id: str | None = None
    customer_candidates: list[dict[str, Any]] = []
    customer_default_terms: int | None = None
    buyer = merged.buyerName
    if buyer:
        exact = [
            c
            for c in customers
            if normalize_name(str(c.get("legalName") or "")) == normalize_name(buyer)
            or normalize_name(str(c.get("displayName") or "")) == normalize_name(buyer)
        ]
        if len(exact) == 1:
            customer_partner_id = str(exact[0].get("partnerId"))
            customer_default_terms = exact[0].get("defaultPaymentTermsDays")
        else:
            scored = sorted(
                (
                    (
                        max(
                            similarity(buyer, str(c.get("legalName") or "")),
                            similarity(buyer, str(c.get("displayName") or "")),
                        ),
                        c,
                    )
                    for c in customers
                ),
                key=lambda pair: pair[0],
                reverse=True,
            )
            customer_candidates = [
                {
                    "partnerId": str(c.get("partnerId")),
                    "code": _str(c.get("partnerCode")),
                    "name": _str(c.get("displayName") or c.get("legalName")),
                }
                for score, c in scored
                if score >= 0.6
            ][:3]
    if customer_partner_id is None:
        warnings.append("customer_unresolved")

    # Supplier / currency
    if merged.supplierName and similarity(merged.supplierName, entity_name) < 0.6:
        warnings.append("addressed_to_other_company")
    normalized_currency = normalize_currency(merged.currency)
    if normalized_currency and currency_code and normalized_currency != currency_code:
        warnings.append("currency_differs")

    # Lines
    figures: list[str | None] = [merged.subtotal, merged.taxAmount, merged.total]
    for line in merged.lines or []:
        figures.extend([line.quantity, line.unitPrice, line.amount])
    number_parser = DocumentNumberParser(figures)
    proposal_lines: list[dict[str, Any]] = []
    parsed_amounts: list[Decimal] = []
    for index, line in enumerate(merged.lines or []):
        numbers = number_parser.parse_line(line.quantity, line.unitPrice, line.amount)
        if numbers.amount is not None:
            parsed_amounts.append(numbers.amount)

        item_id: str | None = None
        matched_by: str | None = None
        item_candidates: list[dict[str, Any]] = []
        matched_item: dict[str, Any] | None = None
        if line.itemCode:
            exact_item = next(
                (
                    i
                    for i in items
                    if str(i.get("itemCode") or "").lower() == line.itemCode.lower()
                ),
                None,
            )
            if exact_item is not None:
                matched_item = exact_item
                matched_by = "code"
        if matched_item is None and line.description:
            scored_items = sorted(
                (
                    (similarity(line.description, str(i.get("name") or "")), i)
                    for i in items
                ),
                key=lambda pair: pair[0],
                reverse=True,
            )
            best = scored_items[0] if scored_items else (0.0, None)
            second = scored_items[1][0] if len(scored_items) > 1 else 0.0
            if best[1] is not None and best[0] >= 0.9 and best[0] - second >= 0.1:
                matched_item = best[1]
                matched_by = "description"
            else:
                item_candidates = [
                    {
                        "itemId": str(i.get("itemId")),
                        "code": _str(i.get("itemCode")),
                        "name": _str(i.get("name")),
                    }
                    for score, i in scored_items
                    if score >= 0.5
                ][:3]
        if matched_item is not None:
            item_id = str(matched_item.get("itemId"))

        ordered_uom_id: str | None = None
        unit_unresolved = False
        if line.unit and matched_item is not None:
            uom = next(
                (
                    u
                    for u in (matched_item.get("allowedUoms") or [])
                    if str(u.get("uomCode") or "").lower() == line.unit.lower()
                ),
                None,
            )
            if uom is not None:
                ordered_uom_id = str(uom.get("uomId"))
            else:
                unit_unresolved = True
        elif line.unit:
            unit_unresolved = True

        flags: list[str] = []
        if item_id is None:
            flags.append("item_unresolved")
        if matched_by == "description":
            flags.append("matched_by_description")
        if unit_unresolved:
            flags.append("unit_unresolved")
        flags.extend(numbers.flags)

        proposal_lines.append(
            {
                "printed": {
                    "page": (
                        line_pages[index]
                        if line_pages and index < len(line_pages)
                        else 1
                    ),
                    "lineNumber": line.lineNumber,
                    "itemCode": line.itemCode,
                    "description": line.description,
                    "quantity": line.quantity,
                    "unit": line.unit,
                    "unitPrice": line.unitPrice,
                    "amount": line.amount,
                },
                "itemId": item_id,
                "itemCandidates": item_candidates,
                "matchedBy": matched_by,
                "orderedUomId": ordered_uom_id,
                "orderedQuantity": (
                    str(numbers.quantity) if numbers.quantity is not None else None
                ),
                "unitPrice": (
                    str(numbers.unit_price) if numbers.unit_price is not None else None
                ),
                "flags": flags,
            }
        )

    # Totals
    if merged.subtotal and parsed_amounts:
        line_sum = sum(parsed_amounts, Decimal(0))
        parsed_subtotal = number_parser.parse_figure(merged.subtotal)
        if parsed_subtotal is not None:
            if abs(parsed_subtotal - line_sum) > TOLERANCE:
                warnings.append("totals_mismatch")
        else:
            from athera_assistant.numbers import readings_for

            subtotal_readings = readings_for(merged.subtotal)
            if subtotal_readings and not any(
                abs(reading - line_sum) <= TOLERANCE for reading in subtotal_readings
            ):
                warnings.append("totals_mismatch")

    warnings.extend(extra_warnings)

    payment_terms = parse_payment_terms_days(merged.paymentTerms)
    if payment_terms is None:
        payment_terms = customer_default_terms

    parsed_delivery = parse_date(merged.requestedDeliveryDate)
    customer_reference = (merged.poNumber or "")[:80] or None
    notes = (merged.notes or "")[:300] or None

    return {
        "kind": "SALES_ORDER_DRAFT",
        "source": {
            "attachmentId": attachment_id,
            "fileName": file_name,
            "pages": page_count,
            "methods": methods,
        },
        "document": {
            "buyerName": merged.buyerName,
            "supplierName": merged.supplierName,
            "poNumber": merged.poNumber,
            "poDate": merged.poDate,
            "requestedDeliveryDate": merged.requestedDeliveryDate,
            "paymentTerms": merged.paymentTerms,
            "deliveryAddress": merged.deliveryAddress,
            "currency": merged.currency,
            "notes": merged.notes,
            "subtotal": merged.subtotal,
            "taxAmount": merged.taxAmount,
            "total": merged.total,
        },
        "draft": {
            "customerPartnerId": customer_partner_id,
            "customerCandidates": customer_candidates,
            "customerReference": customer_reference,
            "requestedDeliveryDate": (
                parsed_delivery.isoformat() if parsed_delivery else None
            ),
            "deliveryAddress": merged.deliveryAddress,
            "paymentTermsDays": payment_terms,
            "notes": notes,
            "lines": proposal_lines,
        },
        "warnings": warnings,
    }
