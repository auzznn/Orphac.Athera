import re
from dataclasses import dataclass, field
from uuid import UUID

from athera_assistant.contracts import Citation


@dataclass(frozen=True)
class SeenRecord:
    record_type: str
    record_id: UUID
    number: str
    label: str | None
    detail_read: bool = False


@dataclass
class CitationRecorder:
    records: list[SeenRecord] = field(default_factory=list)

    def record(
        self,
        record_type: str,
        record_id: object,
        number: object,
        label: object = None,
        *,
        detail_read: bool = False,
    ) -> None:
        try:
            rid = UUID(str(record_id))
        except (ValueError, TypeError, AttributeError):
            return
        if not number:
            return
        text_label = str(label).strip() if label else None
        if text_label is not None and (not text_label or len(text_label) > 160):
            text_label = None
        item = SeenRecord(record_type, rid, str(number), text_label, detail_read)
        for index, existing in enumerate(self.records):
            if (
                existing.record_type == item.record_type
                and existing.record_id == item.record_id
            ):
                new_label = existing.label or item.label
                new_detail = existing.detail_read or detail_read
                if new_label != existing.label or new_detail != existing.detail_read:
                    self.records[index] = SeenRecord(
                        existing.record_type,
                        existing.record_id,
                        existing.number,
                        new_label,
                        new_detail,
                    )
                return
        self.records.append(item)


def number_position(answer: str, number: str) -> int:
    match = re.search(rf"(?<![A-Za-z0-9]){re.escape(number)}(?![A-Za-z0-9])", answer)
    return match.start() if match else 10**9


def select_citations(records: list[SeenRecord], answer: str) -> list[Citation]:
    mentioned = [
        r
        for r in sorted(records, key=lambda r: number_position(answer, r.number))
        if number_position(answer, r.number) < 10**9
    ]
    chosen = mentioned or [r for r in records if r.detail_read]
    return [
        Citation(
            record_type=r.record_type,
            record_id=r.record_id,
            number=r.number,
            label=r.label,
        )
        for r in chosen[:20]
    ]
