from typing import Literal
from uuid import UUID

from pydantic import BaseModel, ConfigDict, Field
from pydantic.alias_generators import to_camel


class CamelModel(BaseModel):
    model_config = ConfigDict(alias_generator=to_camel, populate_by_name=True)


class RecordContext(CamelModel):
    record_type: Literal["PURCHASE_ORDER", "SALES_ORDER"]
    record_id: UUID


class HistoryTurn(CamelModel):
    question: str
    answer: str


class RunRequest(CamelModel):
    run_id: UUID
    run_token: str
    tenant_id: UUID
    entity_id: UUID
    locale: Literal["id-ID", "en-US"]
    message: str = Field(min_length=1, max_length=4000)
    context: RecordContext | None = None
    history: list[HistoryTurn] = Field(default_factory=list, max_length=8)
    permissions: list[str]
    readable_endpoints: list[str]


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
