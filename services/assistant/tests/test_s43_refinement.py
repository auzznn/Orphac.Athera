import json

import httpx2
from conftest import (
    ENTITY,
    SERVICE_KEY,
    TENANT,
    po_row,
    run_payload,
    workspace_response,
)
from fastapi.testclient import TestClient
from pydantic_ai.messages import ModelResponse, TextPart, ToolCallPart
from pydantic_ai.models.function import FunctionModel
from pydantic_ai.models.openai import OpenAIChatModel
from pydantic_ai.providers.openai import OpenAIProvider

import athera_assistant.main as main_module
from athera_assistant.answer import normalize_answer
from athera_assistant.main import create_app, inaccessible_areas
from athera_assistant.settings import Settings
from athera_assistant.tools.registry import TOOLS
from athera_assistant.tools.spec import ToolSpec


def workspace_transport():
    def handler(request):
        if request.url.path == f"/api/workspaces/{TENANT}/entities/{ENTITY}":
            return httpx2.Response(200, json=workspace_response())
        if request.url.path.endswith("/procurement/purchase-orders"):
            return httpx2.Response(200, json={"items": [po_row()]})
        return httpx2.Response(404, json={})

    return httpx2.MockTransport(handler)


def instruction_line(instructions: str) -> str:
    return next(
        line
        for line in instructions.splitlines()
        if line.startswith("- Areas of Athera this person cannot read")
    )


def test_no_access_areas_none_and_partial_area(monkeypatch, settings):
    observed = []

    def model_fn(messages, info):
        observed.append(messages[-1].instructions if messages else "")
        return ModelResponse(parts=[TextPart("done")], model_name="x")

    client = TestClient(
        create_app(
            settings,
            model=FunctionModel(model_fn, model_name="x"),
            erp_transport=workspace_transport(),
        )
    )
    response = client.post(
        "/v1/runs", json=run_payload(), headers={"X-Athera-Service-Key": SERVICE_KEY}
    )
    assert response.status_code == 200
    line = instruction_line(observed[-1])
    assert "sales orders" in line
    assert "purchasing" not in line

    all_permissions = sorted({p for spec in TOOLS for p in spec.permissions})
    response = client.post(
        "/v1/runs",
        json=run_payload(permissions=all_permissions),
        headers={"X-Athera-Service-Key": SERVICE_KEY},
    )
    assert response.status_code == 200
    assert instruction_line(observed[-1]).startswith(
        "- Areas of Athera this person cannot read in this legal entity: none."
    )

    one = ToolSpec(
        "one",
        "",
        "One",
        "/one",
        (),
        {},
        frozenset({"area.one"}),
        {},
        area="paired area",
    )
    two = ToolSpec(
        "two",
        "",
        "Two",
        "/two",
        (),
        {},
        frozenset({"area.two"}),
        {},
        area="paired area",
    )
    monkeypatch.setattr(main_module, "TOOLS", (one, two))
    assert inaccessible_areas({"area.one"}) == "none"
    assert inaccessible_areas(set()) == "paired area"


def test_answer_normalization_cases():
    assert normalize_answer("**PO-1** is __open__") == "PO-1 is open"
    assert normalize_answer("# Title\n- a") == "Title\n- a"
    assert normalize_answer("use `this` code") == "use this code"
    assert normalize_answer("ITM_A__B") == "ITM_A__B"


def test_normalization_preserves_citations_and_empty_is_model_error(settings):
    calls = []

    def model_fn(messages, info):
        if not calls:
            calls.append("tool")
            return ModelResponse(
                parts=[ToolCallPart("list_purchase_orders", {})], model_name="x"
            )
        return ModelResponse(
            parts=[TextPart("**PO-2026-0001** is __open__")], model_name="x"
        )

    client = TestClient(
        create_app(
            settings,
            model=FunctionModel(model_fn, model_name="x"),
            erp_transport=workspace_transport(),
        )
    )
    response = client.post(
        "/v1/runs", json=run_payload(), headers={"X-Athera-Service-Key": SERVICE_KEY}
    )
    assert response.status_code == 200
    body = response.json()
    assert body["answer"] == "PO-2026-0001 is open"
    assert body["citations"][0]["number"] == "PO-2026-0001"

    empty = FunctionModel(
        lambda m, i: ModelResponse(parts=[TextPart("**")], model_name="x"),
        model_name="x",
    )
    client = TestClient(
        create_app(settings, model=empty, erp_transport=workspace_transport())
    )
    response = client.post(
        "/v1/runs", json=run_payload(), headers={"X-Athera-Service-Key": SERVICE_KEY}
    )
    assert response.status_code == 502
    assert response.json() == {"errorCode": "model_error"}


def make_openai_client(settings, captured):
    async def asgi_app(scope, receive, send):
        body = b""
        while True:
            event = await receive()
            if event["type"] == "http.request":
                body += event.get("body", b"")
                if not event.get("more_body"):
                    break
        captured.append(json.loads(body))
        payload = {
            "id": "chatcmpl-test",
            "object": "chat.completion",
            "created": 0,
            "model": "fake-model",
            "choices": [
                {
                    "index": 0,
                    "message": {"role": "assistant", "content": "done"},
                    "finish_reason": "stop",
                }
            ],
            "usage": {"prompt_tokens": 1, "completion_tokens": 1, "total_tokens": 2},
        }
        encoded = json.dumps(payload).encode()
        await send(
            {
                "type": "http.response.start",
                "status": 200,
                "headers": [(b"content-type", b"application/json")],
            }
        )
        await send({"type": "http.response.body", "body": encoded})

    http_client = httpx2.AsyncClient(
        transport=httpx2.ASGITransport(app=asgi_app),
        base_url="http://capture.test",
    )
    provider = OpenAIProvider(
        base_url="http://capture.test/v1", api_key="unused", http_client=http_client
    )
    return OpenAIChatModel("fake-model", provider=provider)


def post_with_reasoning_setting(settings, effort):
    captured = []
    configured = Settings(
        service_key=SERVICE_KEY,
        model_base_url="http://localhost/v1",
        model_name="fake-model",
        model_reasoning_effort=effort,
    )
    model = make_openai_client(configured, captured)
    client = TestClient(
        create_app(configured, model=model, erp_transport=workspace_transport())
    )
    response = client.post(
        "/v1/runs", json=run_payload(), headers={"X-Athera-Service-Key": SERVICE_KEY}
    )
    assert response.status_code == 200
    return captured[0]


def test_reasoning_effort_none_reaches_chat_completions_body(settings):
    body = post_with_reasoning_setting(settings, "none")
    assert body["reasoning_effort"] == "none"


def test_reasoning_effort_unset_is_absent(settings):
    body = post_with_reasoning_setting(settings, None)
    assert "reasoning_effort" not in body


def test_prompt_version_is_current(settings):
    model = FunctionModel(
        lambda m, i: ModelResponse(parts=[TextPart("done")], model_name="x"),
        model_name="x",
    )
    client = TestClient(
        create_app(settings, model=model, erp_transport=workspace_transport())
    )
    response = client.post(
        "/v1/runs", json=run_payload(), headers={"X-Athera-Service-Key": SERVICE_KEY}
    )
    assert response.status_code == 200
    assert response.json()["promptVersion"] == "s45.1"
