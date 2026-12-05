"""Locale-ambiguous printed number parsing.

Every printed figure of the document is evidence for the document's number
convention: a figure containing both `.` and `,` proves the later mark is the
decimal mark and the other the grouping mark; a figure containing the same
mark two or more times proves that mark is the grouping mark (a number cannot
have two decimal marks). Contradictory evidence means there is no convention.

With a convention, every figure is parsed by it: the grouping mark is removed
and the other mark, if present, is the decimal mark. Without a convention,
unambiguous figures parse directly and a line's ambiguous figures are resolved
only when exactly one combination of readings satisfies
quantity x unit price = amount (difference at most 0.5). Several consistent
combinations (the scale-equivalent case) or none leave the ambiguous figures
empty with their flags; no reading is preferred. `amount_mismatch` is flagged
when all three figures of a line are parsed and quantity x unit price differs
from the amount by more than 0.5.
"""

import re
from collections.abc import Iterable
from dataclasses import dataclass, field
from datetime import date
from decimal import Decimal, InvalidOperation

_MARKS = re.compile(r"[^\d.,\-]")

TOLERANCE = Decimal("0.5")


def _clean(value: str | None) -> str:
    if value is None:
        return ""
    return _MARKS.sub("", value.strip()).lstrip("-") if value.strip() else ""


def _negative(value: str | None) -> bool:
    return bool(value) and _MARKS.sub("", value.strip()).startswith("-")


def _decimal(text: str, negative: bool) -> Decimal | None:
    try:
        value = Decimal(text)
    except InvalidOperation:
        return None
    return -value if negative else value


def _readings(cleaned_body: str, negative: bool) -> list[Decimal]:
    """All readings of a cleaned numeric body, most natural first."""
    if not cleaned_body or not re.fullmatch(r"[\d.,]+", cleaned_body):
        return []
    body = cleaned_body
    has_dot = "." in body
    has_comma = "," in body
    candidates: list[str] = []
    if has_dot and has_comma:
        if body.rfind(".") > body.rfind(","):
            decimal_mark, thousands_mark = ".", ","
        else:
            decimal_mark, thousands_mark = ",", "."
        stripped = body.replace(thousands_mark, "")
        candidates.append(stripped.replace(decimal_mark, "."))
    elif has_dot or has_comma:
        mark = "." if has_dot else ","
        parts = body.split(mark)
        if len(parts) == 1:
            candidates.append(body)
        elif len(parts) == 2 and len(parts[1]) != 3:
            candidates.append(parts[0] + "." + parts[1])
        elif all(parts[1:]) and all(len(p) == 3 for p in parts[1:]):
            candidates.append(body.replace(mark, ""))
            decimal_candidate = parts[0] + "".join(parts[1:-1]) + "." + parts[-1]
            candidates.append(decimal_candidate)
        else:
            candidates.append(body.replace(mark, ""))
    else:
        candidates.append(body)
    readings: list[Decimal] = []
    for candidate in candidates:
        value = _decimal(candidate, negative)
        if value is not None and value not in readings:
            readings.append(value)
    return readings


def readings_for(value: str | None) -> list[Decimal]:
    if value is None:
        return []
    return _readings(_clean(value), _negative(value))


def _convention_evidence(value: str | None) -> str | None:
    """Grouping-mark evidence from one figure: '.', ',' or None."""
    body = _clean(value)
    if not body:
        return None
    has_dot = "." in body
    has_comma = "," in body
    if has_dot and has_comma:
        # The later mark is the decimal mark; the other is the grouping mark.
        return "," if body.rfind(".") > body.rfind(",") else "."
    if has_dot and body.count(".") >= 2:
        return "."
    if has_comma and body.count(",") >= 2:
        return ","
    return None


def detect_convention(figures: Iterable[str | None]) -> str | None:
    """The document's grouping mark, or None when evidence is missing or
    contradictory."""
    evidence = {_convention_evidence(figure) for figure in figures}
    evidence.discard(None)
    if len(evidence) == 1:
        return evidence.pop()
    return None


def parse_by_convention(value: str | None, grouping_mark: str) -> Decimal | None:
    if value is None:
        return None
    body = _clean(value)
    if not body or not re.fullmatch(r"[\d.,]+", body):
        return None
    decimal_mark = "," if grouping_mark == "." else "."
    stripped = body.replace(grouping_mark, "")
    if stripped.count(decimal_mark) > 1:
        return None
    if decimal_mark in stripped:
        parts = stripped.split(decimal_mark)
        if len(parts) != 2 or not parts[0] or not parts[1]:
            return None
        text = parts[0] + "." + parts[1]
    else:
        text = stripped
    if not re.fullmatch(r"\d+(\.\d+)?", text):
        return None
    return _decimal(text, _negative(value))


@dataclass
class LineNumbers:
    quantity: Decimal | None
    unit_price: Decimal | None
    amount: Decimal | None
    flags: list[str] = field(default_factory=list)


def _parse_line_without_convention(
    quantity: str | None, unit_price: str | None, amount: str | None
) -> LineNumbers:
    q_readings = readings_for(quantity)
    p_readings = readings_for(unit_price)
    a_readings = readings_for(amount)

    consistent: list[tuple[Decimal, Decimal, Decimal]] = []
    if q_readings and p_readings and a_readings:
        for q in q_readings:
            for p in p_readings:
                for a in a_readings:
                    if abs(q * p - a) <= TOLERANCE:
                        combo = (q, p, a)
                        if combo not in consistent:
                            consistent.append(combo)

    if len(consistent) == 1:
        q, p, a = consistent[0]
        return LineNumbers(q, p, a, [])

    # Several consistent combinations or none: ambiguous figures stay empty
    # with their flags; unambiguous figures are used as parsed.
    flags: list[str] = []
    q: Decimal | None = q_readings[0] if len(q_readings) == 1 else None
    p: Decimal | None = p_readings[0] if len(p_readings) == 1 else None
    a: Decimal | None = a_readings[0] if len(a_readings) == 1 else None
    if len(q_readings) != 1 and quantity is not None:
        flags.append("quantity_unreadable")
    if len(p_readings) != 1 and unit_price is not None:
        flags.append("price_unreadable")
    if q is not None and p is not None and a is not None and abs(q * p - a) > TOLERANCE:
        flags.append("amount_mismatch")
    return LineNumbers(q, p, a, flags)


class DocumentNumberParser:
    """Parses all figures of one document with a shared convention."""

    def __init__(self, figures: Iterable[str | None]):
        self.convention = detect_convention(list(figures))

    def parse_figure(self, value: str | None) -> Decimal | None:
        if self.convention is not None:
            return parse_by_convention(value, self.convention)
        readings = readings_for(value)
        if len(readings) == 1:
            return readings[0]
        return None

    def parse_line(
        self, quantity: str | None, unit_price: str | None, amount: str | None
    ) -> LineNumbers:
        if self.convention is None:
            return _parse_line_without_convention(quantity, unit_price, amount)
        q = parse_by_convention(quantity, self.convention)
        p = parse_by_convention(unit_price, self.convention)
        a = parse_by_convention(amount, self.convention)
        flags: list[str] = []
        if q is None and quantity is not None:
            flags.append("quantity_unreadable")
        if p is None and unit_price is not None:
            flags.append("price_unreadable")
        if (
            q is not None
            and p is not None
            and a is not None
            and abs(q * p - a) > TOLERANCE
        ):
            flags.append("amount_mismatch")
        return LineNumbers(q, p, a, flags)


def parse_iso_date(value: str | None) -> str | None:
    if not value:
        return None
    try:
        return date.fromisoformat(value.strip()).isoformat()
    except ValueError:
        return None
