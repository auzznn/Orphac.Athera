from collections.abc import AsyncIterable, Awaitable, Callable
from typing import Any, Literal

import httpx2
from openai import AsyncOpenAI
from pydantic_ai import Agent, RunContext, Tool, UsageLimits
from pydantic_ai.messages import (
    AgentStreamEvent,
    ModelRequest,
    ModelResponse,
    PartDeltaEvent,
    PartStartEvent,
    TextPart,
    TextPartDelta,
    ToolCallPart,
    UserPromptPart,
)
from pydantic_ai.models import Model
from pydantic_ai.models.openai import OpenAIChatModel, OpenAIChatModelSettings
from pydantic_ai.providers.openai import OpenAIProvider

from athera_assistant.contracts import HistoryTurn, RunRequest
from athera_assistant.settings import Settings
from athera_assistant.tools.deps import ToolDeps
from athera_assistant.tools.registry import TOOLS
from athera_assistant.tools.spec import ToolSpec

StreamOutput = Callable[[str, object], Awaitable[None]]


def build_tools() -> list[Tool[ToolDeps]]:
    tools: list[Tool[ToolDeps]] = []
    for spec in TOOLS:

        def prepare(
            ctx: RunContext[ToolDeps], tool_def: Any, spec: ToolSpec = spec
        ) -> Any:
            if spec.endpoint_name not in ctx.deps.readable_endpoints:
                return None
            if not ctx.deps.permissions.intersection(spec.permissions):
                return None
            return tool_def

        tools.append(
            Tool(
                spec.function,
                name=spec.name,
                description=spec.description,
                prepare=prepare,
            )
        )
    return tools


def build_model(settings: Settings) -> OpenAIChatModel:
    timeout = httpx2.Timeout(settings.run_timeout_seconds, connect=10.0)
    http_client = httpx2.AsyncClient(timeout=timeout)
    openai_client = AsyncOpenAI(
        base_url=settings.model_base_url,
        api_key=settings.model_api_key,
        http_client=http_client,
        timeout=timeout,
    )
    provider = OpenAIProvider(openai_client=openai_client)
    return OpenAIChatModel(settings.model_name, provider=provider)


def history_messages(history: list[HistoryTurn]) -> list[ModelRequest | ModelResponse]:
    messages: list[ModelRequest | ModelResponse] = []
    for turn in history:
        messages.append(ModelRequest(parts=[UserPromptPart(turn.question)]))
        messages.append(ModelResponse(parts=[TextPart(turn.answer)]))
    return messages


def create_agent(
    model: Model,
    *,
    reasoning_effort: Literal["none", "low", "medium", "high"] | None = None,
    with_tools: bool = True,
    max_tokens: int = 2000,
) -> Agent[ToolDeps, str]:
    model_settings = OpenAIChatModelSettings(temperature=0.2, max_tokens=max_tokens)
    if reasoning_effort is not None:
        model_settings["openai_reasoning_effort"] = reasoning_effort
    return Agent(
        model,
        deps_type=ToolDeps,
        tools=build_tools() if with_tools else [],
        model_settings=model_settings,
    )


async def run_agent(
    *,
    agent: Agent[ToolDeps, str],
    deps: ToolDeps,
    request: RunRequest,
    instructions: str,
    max_steps: int,
    emit: StreamOutput | None = None,
) -> Any:
    async def stream_text(
        _context: RunContext[ToolDeps], events: AsyncIterable[AgentStreamEvent]
    ) -> None:
        assert emit is not None
        sent_text = False
        calling_tool = False
        async for event in events:
            if isinstance(event, PartStartEvent) and isinstance(
                event.part, ToolCallPart
            ):
                if sent_text:
                    await emit("reset", None)
                calling_tool = True
                sent_text = False
            if calling_tool:
                continue
            if isinstance(event, PartStartEvent) and isinstance(event.part, TextPart):
                await emit("text", event.part.content)
                sent_text = True
            if isinstance(event, PartDeltaEvent) and isinstance(
                event.delta, TextPartDelta
            ):
                await emit("text", event.delta.content_delta)
                sent_text = True

    return await agent.run(
        request.message,
        deps=deps,
        instructions=instructions,
        message_history=history_messages(request.history),
        usage_limits=UsageLimits(request_limit=max_steps),
        event_stream_handler=stream_text if emit is not None else None,
    )
