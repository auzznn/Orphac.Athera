"""Interpretation of printed dates, payment terms and currency.

The model copies these as printed; code interprets them here.
"""

import re
from datetime import date

_MONTHS: dict[str, int] = {}


def _register(names: list[str], month: int) -> None:
    for name in names:
        _MONTHS[name] = month


_INDONESIAN = [
    "januari",
    "februari",
    "maret",
    "april",
    "mei",
    "juni",
    "juli",
    "agustus",
    "september",
    "oktober",
    "november",
    "desember",
]
_ENGLISH = [
    "january",
    "february",
    "march",
    "april",
    "may",
    "june",
    "july",
    "august",
    "september",
    "october",
    "november",
    "december",
]
for _index, (_id_name, _en_name) in enumerate(zip(_INDONESIAN, _ENGLISH), start=1):
    variants = {_id_name, _id_name[:3], _en_name, _en_name[:3]}
    for variant in variants:
        # Colliding spellings across the two languages always mean the same
        # month, so a plain assignment is safe.
        _MONTHS[variant] = _index

_MONTH_NAME = re.compile(
    r"^\s*(?:(\d{1,2})\s+([a-zA-Z.]+)\s+(\d{4})|([a-zA-Z.]+)\s+(\d{1,2})\s*[,]?\s+(\d{4}))\s*$"
)
_NUMERIC = re.compile(r"^\s*(\d{1,2})[/\-](\d{1,2})[/\-](\d{4})\s*$")


def _month_number(name: str) -> int | None:
    return _MONTHS.get(name.lower().rstrip("."))


def parse_date(text: str | None) -> date | None:
    if not text:
        return None
    cleaned = re.sub(r"[,]", " ", text.strip())
    cleaned = re.sub(r"\s+", " ", cleaned)
    try:
        return date.fromisoformat(text.strip())
    except ValueError:
        pass
    match = _MONTH_NAME.match(cleaned)
    if match:
        if match.group(1):
            day = int(match.group(1))
            month = _month_number(match.group(2))
            year = int(match.group(3))
        else:
            month = _month_number(match.group(4))
            day = int(match.group(5))
            year = int(match.group(6))
        if month:
            try:
                return date(year, month, day)
            except ValueError:
                return None
        return None
    numeric = _NUMERIC.match(text.strip())
    if numeric:
        first, second, year = (
            int(numeric.group(1)),
            int(numeric.group(2)),
            int(numeric.group(3)),
        )
        candidates: list[date] = []
        for day, month in ((first, second), (second, first)):
            try:
                candidate = date(year, month, day)
            except ValueError:
                continue
            if candidate not in candidates:
                candidates.append(candidate)
        if len(candidates) == 1:
            return candidates[0]
        return None
    return None


_TERMS_BEFORE = re.compile(r"(\d+)\s*(?:hari|days?)\b", re.IGNORECASE)
_TERMS_NET = re.compile(r"\bnet\s*(\d+)\b", re.IGNORECASE)


def parse_payment_terms_days(text: str | None) -> int | None:
    if not text:
        return None
    before = _TERMS_BEFORE.search(text)
    if before:
        return int(before.group(1))
    net = _TERMS_NET.search(text)
    if net:
        return int(net.group(1))
    return None


def normalize_currency(text: str | None) -> str | None:
    if not text:
        return None
    stripped = text.strip()
    lowered = stripped.lower().rstrip(".")
    if lowered in ("rp", "idr", "rupiah"):
        return "IDR"
    if lowered in ("usd", "us$"):
        return "USD"
    if re.fullmatch(r"[A-Z]{3}", stripped):
        return stripped
    return None
