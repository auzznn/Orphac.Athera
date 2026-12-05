from typing import Any, Literal
from uuid import UUID

from pydantic import BaseModel, ConfigDict, Field, model_validator
from pydantic.alias_generators import to_camel


class CamelModel(BaseModel):
    model_config = ConfigDict(alias_generator=to_camel, populate_by_name=True)


class RecordContext(CamelModel):
    record_type: Literal["PURCHASE_ORDER", "SALES_ORDER"]
    record_id: UUID


class HistoryTurn(CamelModel):
    question: str
    answer: str


class AttachmentReference(CamelModel):
    attachment_id: UUID
    file_name: str


class ThreadProposal(CamelModel):
    status: str
    customer_reference: str | None = None
    result_record_number: str | None = None


class RunRequest(CamelModel):
    run_id: UUID
    run_token: str
    tenant_id: UUID
    entity_id: UUID
    locale: Literal["id-ID", "en-US"]
    message: str = Field(max_length=4000)
    context: RecordContext | None = None
    history: list[HistoryTurn] = Field(default_factory=list, max_length=8)
    permissions: list[str]
    readable_endpoints: list[str]
    attachment: AttachmentReference | None = None
    thread_proposals: list[ThreadProposal] = Field(default_factory=list)

    @model_validator(mode="after")
    def message_or_attachment_required(self) -> "RunRequest":
        if not self.message and self.attachment is None:
            raise ValueError("message must not be empty when no attachment is present")
        return self


class Citation(CamelModel):
    record_type: str
    record_id: UUID
    number: str
    label: str | None = None


class Usage(CamelModel):
    input_tokens: int
    output_tokens: int
    requests: int


class RunResponse(CamelModel):
    answer: str
    citations: list[Citation]
    transcript: list[object]
    model_id: str
    prompt_version: str
    usage: Usage
    proposal: dict[str, Any] | None = None
