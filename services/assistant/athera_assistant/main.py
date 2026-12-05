import asyncio
import json
import logging
import os
import secrets
from datetime import datetime
from zoneinfo import ZoneInfo, ZoneInfoNotFoundError

import httpx2

os.environ.setdefault("PYDANTIC_AI_NO_BANNER", "1")

from fastapi import FastAPI, Request
from fastapi.responses import JSONResponse
from pydantic_ai import (
    Agent,
    ModelAPIError,
    UnexpectedModelBehavior,
    UsageLimitExceeded,
)
from pydantic_ai.models import Model

from athera_assistant.agent import build_model, create_agent, run_agent
from athera_assistant.answer import normalize_answer
from athera_assistant.citations import CitationRecorder, select_citations
from athera_assistant.contracts import RunRequest, RunResponse, Usage
from athera_assistant.erp_client import ErpClient
from athera_assistant.prompt import PROMPT_VERSION, render_prompt
from athera_assistant.settings import Settings
from athera_assistant.tools.deps import ToolDeps
from athera_assistant.tools.registry import TOOLS, WORKSPACE_SPEC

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
) -> FastAPI:
    app = FastAPI()
    model_instance = model if model is not None else build_model(settings)
    agent = create_agent(
        model_instance, reasoning_effort=settings.model_reasoning_effort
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
        started = asyncio.get_running_loop().time()
        try:
            async with asyncio.timeout(settings.run_timeout_seconds):
                return await execute_run(settings, agent, payload, erp_transport)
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


async def execute_run(
    settings: Settings,
    agent: Agent[ToolDeps, str],
    payload: RunRequest,
    erp_transport: httpx2.AsyncBaseTransport | None,
) -> JSONResponse | RunResponse:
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
        instructions = render_prompt(
            language="Bahasa Indonesia" if payload.locale == "id-ID" else "English",
            entity_name=str(entity.get("name") or ""),
            entity_code=str(entity.get("code") or ""),
            currency_code=str(entity.get("functionalCurrencyCode") or ""),
            now_local=now_local.strftime("%Y-%m-%d %H:%M"),
            time_zone=tz_name,
            context_line=context_line(payload),
            no_access_areas=inaccessible_areas(set(payload.permissions)),
        )
        recorder = CitationRecorder()
        deps = ToolDeps(
            run_id=str(payload.run_id),
            erp=erp,
            recorder=recorder,
            permissions=set(payload.permissions),
            readable_endpoints=set(payload.readable_endpoints),
        )
        result = await run_agent(
            agent=agent,
            deps=deps,
            request=payload,
            instructions=instructions,
            max_steps=settings.max_steps,
        )

        answer = (
            normalize_answer(result.output).strip()
            if isinstance(result.output, str)
            else ""
        )
        if not answer:
            logger.info("assistant_empty_answer run_id=%s", payload.run_id)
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
        )
