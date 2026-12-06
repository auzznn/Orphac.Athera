import logging

import httpx2
import pytest
from conftest import (
    ENTITY,
    ITEM_ID,
    PO_ID,
    SERVICE_KEY,
    TENANT,
    po_detail,
    po_row,
    receipt_detail,
    receipt_row,
    run_payload,
    stock_detail,
    workspace_response,
)
from fastapi.testclient import TestClient
from pydantic import ValidationError
from pydantic_ai import ModelAPIError
from pydantic_ai.messages import ModelResponse, TextPart, ToolCallPart
from pydantic_ai.models.function import FunctionModel

from athera_assistant.erp_client import ErpClient
from athera_assistant.main import create_app
from athera_assistant.settings import Settings
from athera_assistant.tools.registry import TOOL_MAP, ToolSpec


def erp_router(calls, overrides=None):
    overrides = overrides or {}

    def handler(request: httpx2.Request) -> httpx2.Response:
        calls.append(
            (
                request.method,
                request.url.path,
                dict(request.url.params),
                request.headers.get("authorization"),
            )
        )
        path = request.url.path
        if path == f"/api/workspaces/{TENANT}/entities/{ENTITY}":
            return httpx2.Response(200, json=workspace_response())
        for suffix, response in overrides.items():
            if path.endswith(suffix):
                if isinstance(response, int):
                    return httpx2.Response(response, json={})
                return httpx2.Response(200, json=response)
        if path.endswith("/procurement/purchase-orders") and str(PO_ID) not in path:
            return httpx2.Response(200, json={"items": [po_row()]})
        if path.endswith(f"/procurement/purchase-orders/{PO_ID}"):
            return httpx2.Response(200, json=po_detail())
        if path.endswith("/receiving/receipts"):
            return httpx2.Response(200, json={"items": [receipt_row()]})
        if path.endswith(f"/receiving/receipts/{receipt_row()['goodsReceiptId']}"):
            return httpx2.Response(200, json=receipt_detail())
        if path.endswith(f"/inventory/items/{ITEM_ID}/detail"):
            return httpx2.Response(200, json=stock_detail())
        return httpx2.Response(404, json={})

    return httpx2.MockTransport(handler)


def scripted_chain_model(decimal_types=None):
    steps = iter(
        [
            ToolCallPart("list_purchase_orders", {"search": "X"}),
            ToolCallPart("get_purchase_order", {"purchase_order_id": str(PO_ID)}),
            ToolCallPart("list_goods_receipts", {"purchase_order_id": str(PO_ID)}),
            ToolCallPart(
                "get_goods_receipt",
                {"goods_receipt_id": receipt_row()["goodsReceiptId"]},
            ),
            ToolCallPart("get_item_stock", {"item_id": str(ITEM_ID)}),
        ]
    )

    def model_fn(messages, info):
        if decimal_types is not None:
            for message in messages:
                for part in getattr(message, "parts", []):
                    content = getattr(part, "content", None)
                    if (
                        isinstance(content, dict)
                        and isinstance(content.get("items"), list)
                        and content["items"]
                    ):
                        decimal_types.append(
                            type(content["items"][0].get("remainingOpenBaseQuantity"))
                        )
        try:
            call = next(steps)
            return ModelResponse(parts=[call], model_name="scripted-model")
        except StopIteration:
            return ModelResponse(
                parts=[
                    TextPart(
                        "PO-2026-0001 is partially received; 1.25 KG of 2.5 KG remains open."
                    )
                ],
                model_name="scripted-model",
            )

    return FunctionModel(model_fn, model_name="scripted-model")


def make_client(settings, model, transport):
    return TestClient(create_app(settings, model=model, erp_transport=transport))


def test_chain_issues_expected_gets_and_cites_order(settings):
    calls = []
    decimal_types = []
    client = make_client(
        settings, scripted_chain_model(decimal_types), erp_router(calls)
    )
    response = client.post(
        "/v1/runs", json=run_payload(), headers={"X-Athera-Service-Key": SERVICE_KEY}
    )
    assert response.status_code == 200
    body = response.json()
    assert body["answer"].startswith("PO-2026-0001")
    assert body["citations"][0]["recordType"] == "PURCHASE_ORDER"
    assert body["citations"][0]["number"] == "PO-2026-0001"
    methods_paths = [(x[0], x[1]) for x in calls]
    assert methods_paths == [
        ("GET", f"/api/workspaces/{TENANT}/entities/{ENTITY}"),
        (
            "GET",
            f"/api/workspaces/{TENANT}/entities/{ENTITY}/procurement/purchase-orders",
        ),
        (
            "GET",
            f"/api/workspaces/{TENANT}/entities/{ENTITY}/procurement/purchase-orders/{PO_ID}",
        ),
        ("GET", f"/api/workspaces/{TENANT}/entities/{ENTITY}/receiving/receipts"),
        (
            "GET",
            f"/api/workspaces/{TENANT}/entities/{ENTITY}/receiving/receipts/{receipt_row()['goodsReceiptId']}",
        ),
        (
            "GET",
            f"/api/workspaces/{TENANT}/entities/{ENTITY}/inventory/items/{ITEM_ID}/detail",
        ),
    ]
    assert all(x[3] == "AtheraRun unit-test-run-token" for x in calls)
    assert all(x[0] == "GET" for x in calls)
    assert str(calls[2][1]).endswith(str(PO_ID))
    # decimals reached the model path as strings, not floats
    assert str in decimal_types
    assert float not in decimal_types
    assert body["answer"]


@pytest.mark.asyncio
async def test_erp_client_rejects_unregistered_tool_non_uuid_and_has_no_write_method():
    async with httpx2.AsyncClient(base_url="http://erp.test") as http:
        client = ErpClient(http, "token", TENANT, ENTITY)
        assert not hasattr(client, "post")
        assert not hasattr(client, "put")
        assert not hasattr(client, "patch")
        assert not hasattr(client, "delete")
        fake = ToolSpec("fake", "", "Fake", "/arbitrary", (), {}, frozenset(), {})
        with pytest.raises(ValueError):
            await client.get(fake)
        with pytest.raises(TypeError):
            await client.get(TOOL_MAP["get_item"], {"itemId": "not-a-uuid"})  # pyright: ignore[reportArgumentType]


def test_tools_hidden_by_permissions_and_readable_list(settings):
    seen = []

    def model_fn(messages, info):
        seen.append([x.name for x in info.function_tools])
        return ModelResponse(
            parts=[TextPart("No answer.")], model_name="scripted-model"
        )

    calls = []
    client = make_client(
        settings,
        FunctionModel(model_fn, model_name="scripted-model"),
        erp_router(calls),
    )
    payload = run_payload(
        permissions=["procurement.read"], readableEndpoints=["GetEntityWorkspaceDetail"]
    )
    response = client.post(
        "/v1/runs", json=payload, headers={"X-Athera-Service-Key": SERVICE_KEY}
    )
    assert response.status_code == 200
    assert seen[0] == []


def test_erp_errors_become_tool_errors(settings):
    async def direct():
        def handler(request):
            if request.url.path.endswith("/partners"):
                return httpx2.Response(403, json={})
            return httpx2.Response(404, json={})

        async with httpx2.AsyncClient(
            base_url="http://erp.test", transport=httpx2.MockTransport(handler)
        ) as http:
            client = ErpClient(http, "token", TENANT, ENTITY)
            assert (await client.get(TOOL_MAP["search_partners"]))[1] == {
                "error": "forbidden"
            }
            assert (await client.get(TOOL_MAP["get_item"], {"itemId": ITEM_ID}))[1] == {
                "error": "not_found"
            }

    import asyncio

    asyncio.run(direct())


def test_error_contracts(settings):
    calls = []
    model = FunctionModel(
        lambda m, i: ModelResponse(parts=[TextPart("ok")], model_name="x"),
        model_name="x",
    )
    client = make_client(settings, model, erp_router(calls))
    assert (
        client.post(
            "/v1/runs", json=run_payload(), headers={"X-Athera-Service-Key": "wrong"}
        ).status_code
        == 401
    )

    def loops(messages, info):
        return ModelResponse(
            parts=[ToolCallPart("list_purchase_orders", {})], model_name="x"
        )

    client = make_client(settings, FunctionModel(loops, model_name="x"), erp_router([]))
    response = client.post(
        "/v1/runs", json=run_payload(), headers={"X-Athera-Service-Key": SERVICE_KEY}
    )
    assert response.status_code == 422
    assert response.json() == {"errorCode": "step_limit_exceeded"}

    def broken(messages, info):
        raise ModelAPIError("fake-model", "down")

    client = make_client(
        settings, FunctionModel(broken, model_name="x"), erp_router([])
    )
    response = client.post(
        "/v1/runs", json=run_payload(), headers={"X-Athera-Service-Key": SERVICE_KEY}
    )
    assert response.status_code == 503
    assert response.json() == {"errorCode": "model_unavailable"}


def test_public_model_host_refused():
    with pytest.raises(ValidationError):
        Settings(
            service_key=SERVICE_KEY,
            model_base_url="https://api.openai.com/v1",
            model_name="gpt-test",
        )


def test_nothing_sensitive_in_logs(settings, caplog):
    calls = []
    model = FunctionModel(
        lambda m, i: ModelResponse(parts=[TextPart("SECRETANSWER")], model_name="x"),
        model_name="x",
    )
    client = make_client(settings, model, erp_router(calls))
    with caplog.at_level(logging.INFO):
        response = client.post(
            "/v1/runs",
            json=run_payload(message="SECRETQUESTION", runToken="SECRETTOKEN"),
            headers={"X-Athera-Service-Key": SERVICE_KEY},
        )
    assert response.status_code == 200
    logs = "\n".join(record.getMessage() for record in caplog.records)
    assert "SECRETTOKEN" not in logs
    assert SERVICE_KEY not in logs
    assert "SECRETQUESTION" not in logs
    assert "SECRETANSWER" not in logs


def test_preflight_failure_empty_answer_and_run_timeout(settings):
    def unavailable_handler(request):
        return httpx2.Response(503, json={})

    model = FunctionModel(
        lambda m, i: ModelResponse(parts=[TextPart("ok")], model_name="x"),
        model_name="x",
    )
    client = make_client(settings, model, httpx2.MockTransport(unavailable_handler))
    response = client.post(
        "/v1/runs", json=run_payload(), headers={"X-Athera-Service-Key": SERVICE_KEY}
    )
    assert response.status_code == 502
    assert response.json() == {"errorCode": "erp_unavailable"}

    calls = []
    empty = FunctionModel(
        lambda m, i: ModelResponse(parts=[TextPart("   ")], model_name="x"),
        model_name="x",
    )
    client = make_client(settings, empty, erp_router(calls))
    response = client.post(
        "/v1/runs", json=run_payload(), headers={"X-Athera-Service-Key": SERVICE_KEY}
    )
    assert response.status_code == 502
    assert response.json() == {"errorCode": "model_error"}

    import time

    def sleeping_model(messages, info):
        time.sleep(2)
        return ModelResponse(parts=[TextPart("too late")], model_name="x")

    timeout_settings = Settings(
        service_key=SERVICE_KEY,
        model_base_url="http://localhost/v1",
        model_name="fake-model",
        run_timeout_seconds=1,
    )
    client = make_client(
        timeout_settings, FunctionModel(sleeping_model, model_name="x"), erp_router([])
    )
    response = client.post(
        "/v1/runs", json=run_payload(), headers={"X-Athera-Service-Key": SERVICE_KEY}
    )
    assert response.status_code == 504
    assert response.json() == {"errorCode": "run_timeout"}


def test_tool_visibility_requires_endpoint_and_permission(settings):
    offered = []

    def model_fn(messages, info):
        offered.append([x.name for x in info.function_tools])
        return ModelResponse(parts=[TextPart("done")], model_name="x")

    calls = []
    client = make_client(
        settings, FunctionModel(model_fn, model_name="x"), erp_router(calls)
    )
    endpoint_list = ["GetEntityWorkspaceDetail", "ListPurchaseOrders"]
    cases = [
        ({"permissions": [], "readableEndpoints": endpoint_list}, False),
        (
            {
                "permissions": ["procurement.read"],
                "readableEndpoints": ["GetEntityWorkspaceDetail"],
            },
            False,
        ),
        (
            {
                "permissions": ["procurement.read"],
                "readableEndpoints": endpoint_list,
            },
            True,
        ),
    ]
    for overrides, expected in cases:
        response = client.post(
            "/v1/runs",
            json=run_payload(**overrides),
            headers={"X-Athera-Service-Key": SERVICE_KEY},
        )
        assert response.status_code == 200
        assert ("list_purchase_orders" in offered[-1]) is expected


@pytest.mark.asyncio
async def test_decimal_lexemes_are_exact_strings_and_integers_stay_integers():
    raw = (
        b'{"items":[{"remainingOpenBaseQuantity":1250.5000,'
        b'"currentOrderedBaseQuantity":0.0000,'
        b'"currentApprovedRevisionNumber":2}]}'
    )

    def handler(request):
        if request.url.path.endswith("/procurement/purchase-orders"):
            return httpx2.Response(
                200, content=raw, headers={"content-type": "application/json"}
            )
        return httpx2.Response(404, json={})

    async with httpx2.AsyncClient(
        base_url="http://erp.test", transport=httpx2.MockTransport(handler)
    ) as http:
        client = ErpClient(http, "token", TENANT, ENTITY)
        _, payload, _ = await client.get(TOOL_MAP["list_purchase_orders"])
    assert isinstance(payload, dict)
    items = payload["items"]
    assert isinstance(items, list)
    item = items[0]
    assert item["remainingOpenBaseQuantity"] == "1250.5000"
    assert item["currentOrderedBaseQuantity"] == "0.0000"
    assert item["currentApprovedRevisionNumber"] == 2
    assert type(item["currentApprovedRevisionNumber"]) is int


def test_model_timeout_uses_run_timeout(settings):
    from athera_assistant.agent import build_model

    settings = Settings(
        service_key=SERVICE_KEY,
        model_base_url="http://localhost/v1",
        model_name="fake-model",
        run_timeout_seconds=77,
    )
    model = build_model(settings)
    openai_client = model._provider._client  # pyright: ignore[reportPrivateUsage]
    http_client = openai_client._client  # pyright: ignore[reportPrivateUsage]
    assert isinstance(openai_client.timeout, httpx2.Timeout)
    assert openai_client.timeout.read == 77
    assert openai_client.timeout.connect == 10.0
    assert http_client.timeout.read == 77
    assert http_client.timeout.connect == 10.0


def test_path_id_arguments_are_required_in_tool_json_schemas(settings):
    seen = []

    def model_fn(messages, info):
        seen.extend(info.function_tools)
        return ModelResponse(parts=[TextPart("done")], model_name="x")

    def handler(request):
        return httpx2.Response(200, json=workspace_response())

    client = make_client(
        settings,
        FunctionModel(model_fn, model_name="x"),
        httpx2.MockTransport(handler),
    )
    payload = run_payload(
        permissions=[
            "partners.read",
            "catalog.read",
            "procurement.read",
            "receiving.read",
            "inventory.read",
            "sales.read",
            "approval.request",
            "ap.read",
            "finance.read",
            "admin.read",
        ],
        readableEndpoints=[spec.endpoint_name for spec in TOOL_MAP.values()]
        + ["GetEntityWorkspaceDetail"],
    )
    response = client.post(
        "/v1/runs", json=payload, headers={"X-Athera-Service-Key": SERVICE_KEY}
    )
    assert response.status_code == 200
    schemas = {tool.name: tool.parameters_json_schema for tool in seen}
    assert len(schemas) == len(TOOL_MAP)
    path_arguments = {
        "get_partner": ["partner_id"],
        "get_item": ["item_id"],
        "get_purchase_order": ["purchase_order_id"],
        "get_goods_receipt": ["goods_receipt_id"],
        "get_valued_acceptance": ["valued_acceptance_id"],
        "get_item_stock": ["item_id"],
        "get_item_valuation_ledger": ["item_id"],
        "get_sales_order": ["sales_order_id"],
    }
    for tool_name, arguments in path_arguments.items():
        assert schemas[tool_name]["required"] == arguments


def test_fractional_decimal_lexemes_reach_model_exactly(settings):
    raw = (
        b'{"items":[{"purchaseOrderId":"'
        + str(PO_ID).encode()
        + b'","draftCode":"DPO-1","poNumber":"PO-1",'
        b'"status":"APPROVED","receivingProgress":"OPEN","supplierPartnerId":"'
        + str(PO_ID).encode()
        + b'","supplierCode":"SUP","supplierName":"Supplier",'
        b'"currencyCode":"IDR","orderDate":"2026-01-01",'
        b'"expectedDeliveryDate":"2026-01-10","currentApprovedRevisionNumber":2,'
        b'"latestRevisionNumber":2,"hasOpenRevision":false,'
        b'"currentGrandTotalAmount":1250.5000,"currentOrderedBaseQuantity":2.0000,'
        b'"acceptedBaseQuantityTotal":0.0000,"remainingOpenBaseQuantity":2.0000,'
        b'"updatedAtUtc":"2026-01-02T00:00:00Z"}]}'
    )
    seen = []

    def handler(request):
        if request.url.path == f"/api/workspaces/{TENANT}/entities/{ENTITY}":
            return httpx2.Response(200, json=workspace_response())
        if request.url.path.endswith("/procurement/purchase-orders"):
            return httpx2.Response(
                200, content=raw, headers={"content-type": "application/json"}
            )
        return httpx2.Response(404, json={})

    def model_fn(messages, info):
        for message in messages:
            for part in getattr(message, "parts", []):
                content = getattr(part, "content", None)
                if isinstance(content, dict) and content.get("items"):
                    seen.append(content["items"][0])
        if not seen:
            return ModelResponse(
                parts=[ToolCallPart("list_purchase_orders", {})], model_name="x"
            )
        return ModelResponse(parts=[TextPart("done")], model_name="x")

    client = make_client(
        settings,
        FunctionModel(model_fn, model_name="x"),
        httpx2.MockTransport(handler),
    )
    response = client.post(
        "/v1/runs", json=run_payload(), headers={"X-Athera-Service-Key": SERVICE_KEY}
    )
    assert response.status_code == 200
    assert seen[0]["currentGrandTotalAmount"] == "1250.5000"
    assert seen[0]["acceptedBaseQuantityTotal"] == "0.0000"
    assert seen[0]["currentApprovedRevisionNumber"] == 2
    assert type(seen[0]["currentApprovedRevisionNumber"]) is int


def test_unexpected_model_behavior_is_model_error_and_internal_error_mapping(
    settings, caplog
):
    from pydantic_ai import UnexpectedModelBehavior

    def unexpected(messages, info):
        raise UnexpectedModelBehavior("misbehaved with sensitive detail")

    client = make_client(
        settings,
        FunctionModel(unexpected, model_name="x"),
        erp_router([]),
    )
    response = client.post(
        "/v1/runs", json=run_payload(), headers={"X-Athera-Service-Key": SERVICE_KEY}
    )
    assert response.status_code == 502
    assert response.json() == {"errorCode": "model_error"}

    def broken(messages, info):
        raise RuntimeError("sensitive runtime detail")

    client = make_client(
        settings, FunctionModel(broken, model_name="x"), erp_router([])
    )
    response = client.post(
        "/v1/runs", json=run_payload(), headers={"X-Athera-Service-Key": SERVICE_KEY}
    )
    assert response.status_code == 500
    assert response.json() == {"errorCode": "internal_error"}
    logs = "\n".join(record.getMessage() for record in caplog.records)
    assert "UnexpectedModelBehavior" in logs
    assert "RuntimeError" in logs
    assert "sensitive detail" not in logs
    assert "misbehaved" not in logs


def test_sse_streams_answer_deltas_and_a_terminal_markdown_answer(settings):
    import json

    async def stream(_messages, _info):
        yield "**Open**"
        yield " purchase orders"

    app = create_app(
        settings,
        model=FunctionModel(stream_function=stream),
        erp_transport=erp_router([]),
    )
    with TestClient(app) as client:
        response = client.post(
            "/v1/runs",
            json=run_payload(),
            headers={
                "X-Athera-Service-Key": SERVICE_KEY,
                "Accept": "text/event-stream",
            },
        )
    assert response.headers["content-type"].startswith("text/event-stream")
    events = [
        json.loads(line.removeprefix("data: "))
        for line in response.text.splitlines()
        if line.startswith("data: ")
    ]
    assert [event["type"] for event in events] == ["text", "text", "completed"]
    assert "".join(event["data"] for event in events[:-1]) == "**Open** purchase orders"
    assert events[-1]["data"]["answer"] == "**Open** purchase orders"
