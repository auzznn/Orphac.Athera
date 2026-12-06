import asyncio
import json
import logging
import os
import secrets
from collections.abc import AsyncIterator
from contextlib import suppress
from datetime import datetime
from zoneinfo import ZoneInfo, ZoneInfoNotFoundError

import httpx2

os.environ.setdefault("PYDANTIC_AI_NO_BANNER", "1")

from fastapi import FastAPI, Request
from fastapi.responses import JSONResponse, StreamingResponse
from pydantic_ai import (
    Agent,
    ModelAPIError,
    UnexpectedModelBehavior,
    UsageLimitExceeded,
)
from pydantic_ai.models import Model

from athera_assistant.agent import StreamOutput, build_model, create_agent, run_agent
from athera_assistant.citations import CitationRecorder, select_citations
from athera_assistant.contracts import RunRequest, RunResponse, Usage
from athera_assistant.erp_client import ErpClient
from athera_assistant.intake import attachment_block, run_intake
from athera_assistant.prompt import PROMPT_VERSION, render_prompt
from athera_assistant.settings import Settings
from athera_assistant.tools.deps import ToolDeps
from athera_assistant.tools.registry import TOOLS, WORKSPACE_SPEC

WORDING_FALLBACK = {
    "en-US": "I read {file_name} and prepared a draft sales order for your review. Nothing has been created yet. Check the draft, especially the points marked for attention, then save it yourself.",
    "id-ID": "Saya membaca {file_name} dan menyiapkan draf pesanan penjualan untuk Anda tinjau. Belum ada yang dibuat. Periksa draf tersebut, terutama bagian yang perlu perhatian, lalu simpan sendiri.",
}

logger = logging.getLogger("athera_assistant")


def error(status: int, code: str) -> JSONResponse:
    return JSONResponse(status_code=status, content={"errorCode": code})


def inaccessible_areas(permissions: set[str]) -> str:
    areas: list[str] = []
    for spec in TOOLS:
        if spec.area not in areas:
            areas.append(spec.area)
    denied = [
        area
        for area in areas
        if all(
            not permissions.intersection(spec.permissions)
            for spec in TOOLS
            if spec.area == area
        )
    ]
    return ", ".join(denied) if denied else "none"


def context_line(request: RunRequest) -> str:
    if request.context is None:
        return "no specific record."
    if request.context.record_type == "PURCHASE_ORDER":
        return f'purchase order with id {request.context.record_id}. When they say "this order", read it with get_purchase_order.'
    return f'sales order with id {request.context.record_id}. When they say "this order", read it with get_sales_order.'


def create_app(
    settings: Settings,
    *,
    model: Model | None = None,
    erp_transport: httpx2.AsyncBaseTransport | None = None,
    extraction_transport: httpx2.AsyncBaseTransport | None = None,
) -> FastAPI:
    app = FastAPI()
    model_instance = model if model is not None else build_model(settings)
    agent = create_agent(
        model_instance, reasoning_effort=settings.model_reasoning_effort
    )
    wording_agent = create_agent(
        model_instance,
        reasoning_effort="none",
        with_tools=False,
        max_tokens=700,
    )

    @app.get("/healthz")
    async def healthz() -> dict[str, str]:
        return {"status": "ok"}

    @app.post("/v1/runs")
    async def runs(payload: RunRequest, request: Request):
        key = request.headers.get("X-Athera-Service-Key", "")
        if not secrets.compare_digest(
            key.encode("utf-8"), settings.service_key.encode("utf-8")
        ):
            return error(401, "unauthorized")
        if request.headers.get("accept") == "text/event-stream":
            return StreamingResponse(
                stream_run(payload),
                media_type="text/event-stream",
                headers={"Cache-Control": "no-store", "X-Accel-Buffering": "no"},
            )
        return await run(payload)

    async def stream_run(payload: RunRequest) -> AsyncIterator[str]:
        events: asyncio.Queue[tuple[str, str]] = asyncio.Queue(maxsize=16)

        async def emit(kind: str, data: object) -> None:
            await events.put(
                (kind, f"data: {json.dumps({'type': kind, 'data': data})}\n\n")
            )

        async def produce() -> None:
            result = await run(payload, emit)
            if isinstance(result, JSONResponse):
                await emit("error", json.loads(bytes(result.body))["errorCode"])
            else:
                await emit("completed", result.model_dump(mode="json", by_alias=True))

        task = asyncio.create_task(produce())
        try:
            while True:
                try:
                    async with asyncio.timeout(10):
                        kind, event = await events.get()
                except TimeoutError:
                    yield ": keepalive\n\n"
                    continue
                yield event
                if kind in ("completed", "error"):
                    break
        finally:
            task.cancel()
            with suppress(asyncio.CancelledError):
                await task

    async def run(
        payload: RunRequest, emit: StreamOutput | None = None
    ) -> JSONResponse | RunResponse:
        started = asyncio.get_running_loop().time()
        try:
            async with asyncio.timeout(settings.run_timeout_seconds):
                return await execute_run(
                    settings,
                    agent,
                    payload,
                    erp_transport,
                    extraction_transport,
                    wording_agent=wording_agent,
                    emit=emit,
                )
        except TimeoutError:
            logger.info(
                "assistant_run_timeout run_id=%s duration_ms=%.1f",
                payload.run_id,
                (asyncio.get_running_loop().time() - started) * 1000,
            )
            return error(504, "run_timeout")
        except UsageLimitExceeded as exc:
            logger.info(
                "assistant_step_limit run_id=%s exception=%s",
                payload.run_id,
                type(exc).__name__,
            )
            return error(422, "step_limit_exceeded")
        except ModelAPIError as exc:
            logger.info(
                "assistant_model_unavailable run_id=%s exception=%s",
                payload.run_id,
                type(exc).__name__,
            )
            return error(503, "model_unavailable")
        except UnexpectedModelBehavior as exc:
            logger.error(
                "assistant_model_error run_id=%s exception=%s",
                payload.run_id,
                type(exc).__name__,
            )
            return error(502, "model_error")
        except Exception as exc:  # noqa: BLE001 - contract requires an undetailed catch-all
            logger.error(
                "assistant_run_error run_id=%s exception=%s",
                payload.run_id,
                type(exc).__name__,
            )
            return error(500, "internal_error")

    return app


def thread_proposals_line(payload: RunRequest) -> str | None:
    if not payload.thread_proposals:
        return None
    parts = []
    for proposal in payload.thread_proposals:
        reference = proposal.customer_reference or "unknown reference"
        text = f"{reference} is {proposal.status}"
        if proposal.result_record_number:
            text += f" as {proposal.result_record_number}"
        parts.append(text)
    return "- Earlier drafts in this conversation: " + "; ".join(parts)


async def execute_run(
    settings: Settings,
    agent: Agent[ToolDeps, str],
    payload: RunRequest,
    erp_transport: httpx2.AsyncBaseTransport | None,
    extraction_transport: httpx2.AsyncBaseTransport | None = None,
    wording_agent: Agent[ToolDeps, str] | None = None,
    emit: StreamOutput | None = None,
) -> JSONResponse | RunResponse:
    run_started = asyncio.get_running_loop().time()
    async with httpx2.AsyncClient(
        base_url=settings.api_base_url, transport=erp_transport, timeout=30.0
    ) as http:
        erp = ErpClient(http, payload.run_token, payload.tenant_id, payload.entity_id)
        workspace_status, workspace, _ = await erp.get(WORKSPACE_SPEC)
        if workspace_status != 200 or not isinstance(workspace, dict):
            logger.info(
                "assistant_preflight_failed run_id=%s status=%s",
                payload.run_id,
                workspace_status,
            )
            return error(502, "erp_unavailable")

        entity = (
            workspace.get("entity", {})
            if isinstance(workspace.get("entity"), dict)
            else {}
        )
        tz_name = str(entity.get("timeZoneId") or "UTC")
        try:
            now_local = datetime.now(ZoneInfo(tz_name))
        except ZoneInfoNotFoundError:
            tz_name = "UTC"
            now_local = datetime.now(ZoneInfo("UTC"))
        entity_name = str(entity.get("name") or "")
        currency_code = str(entity.get("functionalCurrencyCode") or "")
        instructions = render_prompt(
            language="Bahasa Indonesia" if payload.locale == "id-ID" else "English",
            entity_name=entity_name,
            entity_code=str(entity.get("code") or ""),
            currency_code=currency_code,
            now_local=now_local.strftime("%Y-%m-%d %H:%M"),
            time_zone=tz_name,
            context_line=context_line(payload),
            no_access_areas=inaccessible_areas(set(payload.permissions)),
        )
        proposal: dict[str, object] | None = None
        intake_outcome: str | None = None
        if payload.attachment is not None:
            intake = await run_intake(
                settings,
                erp,
                run_id=str(payload.run_id),
                attachment=payload.attachment,
                entity_name=entity_name,
                currency_code=currency_code,
                permissions=set(payload.permissions),
                extraction_transport=extraction_transport,
            )
            proposal = intake.proposal
            intake_outcome = intake.outcome
            instructions += "\n\n" + attachment_block(
                intake.outcome, payload.attachment.file_name, intake.result_json
            )
            proposals_line = thread_proposals_line(payload)
            if proposals_line is not None:
                instructions += "\n" + proposals_line
        recorder = CitationRecorder()
        deps = ToolDeps(
            run_id=str(payload.run_id),
            erp=erp,
            recorder=recorder,
            permissions=set(payload.permissions),
            readable_endpoints=set(payload.readable_endpoints),
        )
        active_agent = agent
        if payload.attachment is not None and wording_agent is not None:
            active_agent = wording_agent
        result = None
        failure_kind = "EmptyAnswer"
        try:
            if payload.attachment is not None:
                elapsed = asyncio.get_running_loop().time() - run_started
                remaining = settings.run_timeout_seconds - elapsed
                budget = max(5.0, min(60.0, remaining - 10.0))
                async with asyncio.timeout(budget):
                    result = await run_agent(
                        agent=active_agent,
                        deps=deps,
                        request=payload,
                        instructions=instructions,
                        max_steps=settings.max_steps,
                        emit=emit,
                    )
            else:
                result = await run_agent(
                    agent=active_agent,
                    deps=deps,
                    request=payload,
                    instructions=instructions,
                    max_steps=settings.max_steps,
                    emit=emit,
                )
        except Exception as exc:
            if intake_outcome != "proposed":
                raise
            failure_kind = (
                "Timeout" if isinstance(exc, TimeoutError) else type(exc).__name__
            )

        answer = ""
        if result is not None and isinstance(result.output, str):
            candidate = result.output.strip()
            if candidate.strip("*_#` \n\r\t"):
                answer = candidate
        if not answer and intake_outcome == "proposed" and proposal is not None:
            logger.info(
                "assistant_wording_fallback run_id=%s exception=%s",
                payload.run_id,
                failure_kind,
            )
            sentence = WORDING_FALLBACK[payload.locale].format(
                file_name=payload.attachment.file_name if payload.attachment else ""
            )
            return RunResponse(
                answer=sentence,
                citations=[],
                transcript=[],
                model_id=settings.model_name,
                prompt_version=PROMPT_VERSION,
                usage=Usage(input_tokens=0, output_tokens=0, requests=0),
                proposal=proposal,
            )
        if not answer:
            logger.info("assistant_empty_answer run_id=%s", payload.run_id)
            return error(502, "model_error")
        if result is None:
            return error(502, "model_error")
        usage = result.usage
        model_name = getattr(result.response, "model_name", None) or settings.model_name
        transcript = json.loads(result.new_messages_json())
        return RunResponse(
            answer=answer,
            citations=select_citations(recorder.records, answer),
            transcript=transcript,
            model_id=str(model_name)[:120],
            prompt_version=PROMPT_VERSION,
            usage=Usage(
                input_tokens=usage.input_tokens or 0,
                output_tokens=usage.output_tokens or 0,
                requests=usage.requests,
            ),
            proposal=proposal,
        )
