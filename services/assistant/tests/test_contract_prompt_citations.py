import json
import uuid
from pathlib import Path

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
from pydantic_ai.messages import ModelResponse, TextPart
from pydantic_ai.models.function import FunctionModel
from pydantic_ai.models.openai import OpenAIChatModel
from pydantic_ai.providers.openai import OpenAIProvider

from athera_assistant.citations import SeenRecord, select_citations
from athera_assistant.main import create_app
from athera_assistant.prompt import PROMPT_VERSION
from athera_assistant.tools.registry import TOOLS
from devtools.fake_model import app as fake_model_app

ROOT = Path(__file__).parents[3]
OPENAPI = json.loads((ROOT / "docs/contracts/openapi.v1.json").read_text())


def resolve(schema):
    while "$ref" in schema:
        schema = OPENAPI["components"]["schemas"][schema["$ref"].split("/")[-1]]
    if "oneOf" in schema:
        non_null = [x for x in schema["oneOf"] if x.get("type") != "null"]
        if len(non_null) == 1:
            return resolve(non_null[0])
    return schema


def operation_for(endpoint_name):
    for path, operations in OPENAPI["paths"].items():
        for method, operation in operations.items():
            if method == "get" and operation.get("operationId") == endpoint_name:
                return path, operation
    raise AssertionError(f"missing endpoint {endpoint_name}")


def assert_projection(schema, projection, where):
    schema = resolve(schema)
    properties = schema.get("properties", {})
    for field, child in projection.items():
        assert field in properties, f"{where}: missing projected field {field}"
        if child is not True:
            child_schema = resolve(properties[field])
            if child_schema.get("type") == "array":
                child_schema = resolve(child_schema["items"])
            assert_projection(child_schema, child, f"{where}.{field}")


def test_tool_contract_walks_openapi():
    for tool in TOOLS:
        path, operation = operation_for(tool.endpoint_name)
        assert tool.path_template == path
        query_names = {
            p["name"] for p in operation.get("parameters", []) if p.get("in") == "query"
        }
        for query_name in tool.query_map.values():
            assert query_name in query_names, (
                f"{tool.name}: query {query_name} not accepted by endpoint"
            )
        response_schema = resolve(
            operation["responses"]["200"]["content"]["application/json"]["schema"]
        )
        if response_schema.get("type") == "array":
            assert_projection(
                resolve(response_schema["items"]), tool.projection, tool.name
            )
        elif tool.list_key:
            assert tool.list_key in response_schema.get("properties", {}), (
                f"{tool.name}: missing list key"
            )
            item_schema = resolve(response_schema["properties"][tool.list_key]["items"])
            assert_projection(item_schema, tool.projection, tool.name)
        elif tool.name == "get_stock_overview":
            item_schema = resolve(response_schema["properties"]["positions"]["items"])
            assert_projection(item_schema, tool.projection, tool.name)
        else:
            assert_projection(response_schema, tool.projection, tool.name)


def test_history_reaches_model_before_new_question(settings):
    seen = []

    def model_fn(messages, info):
        seen.extend(messages)
        return ModelResponse(parts=[TextPart("done")], model_name="history-model")

    def handler(request):
        return httpx2.Response(200, json=workspace_response())

    app = create_app(
        settings,
        model=FunctionModel(model_fn, model_name="history-model"),
        erp_transport=httpx2.MockTransport(handler),
    )
    client = TestClient(app)
    payload = run_payload(
        history=[
            {"question": "first question", "answer": "first answer"},
            {"question": "second question", "answer": "second answer"},
        ]
    )
    response = client.post(
        "/v1/runs", json=payload, headers={"X-Athera-Service-Key": SERVICE_KEY}
    )
    assert response.status_code == 200
    # Flatten the first model invocation's message parts.
    parts = [part for message in seen for part in getattr(message, "parts", [])]
    contents = [getattr(part, "content", None) for part in parts]
    first_q = contents.index("first question")
    first_a = contents.index("first answer")
    second_q = contents.index("second question")
    second_a = contents.index("second answer")
    new_q = contents.index(payload["message"])
    assert first_q < first_a < second_q < second_a < new_q


def test_prompt_rendered_for_both_locales_and_version_returned(settings):
    observed = []

    def model_fn(messages, info):
        observed.append(messages[-1].instructions if messages else None)
        return ModelResponse(parts=[TextPart("answer")], model_name="prompt-model")

    def handler(request):
        return httpx2.Response(200, json=workspace_response())

    app = create_app(
        settings,
        model=FunctionModel(model_fn, model_name="prompt-model"),
        erp_transport=httpx2.MockTransport(handler),
    )
    client = TestClient(app)
    po_context = {"recordType": "PURCHASE_ORDER", "recordId": str(uuid.uuid4())}
    for locale, language in (("en-US", "English"), ("id-ID", "Bahasa Indonesia")):
        response = client.post(
            "/v1/runs",
            json=run_payload(locale=locale, context=po_context),
            headers={"X-Athera-Service-Key": SERVICE_KEY},
        )
        assert response.status_code == 200
        assert response.json()["promptVersion"] == PROMPT_VERSION
    assert len(observed) == 2
    assert "Reply in English." in observed[0]
    assert "Reply in Bahasa Indonesia." in observed[1]
    for instructions in observed:
        assert (
            "Legal entity: Demo Entity (ENT), functional currency IDR." in instructions
        )
        assert (
            f'purchase order with id {po_context["recordId"]}. When they say "this order", read it with get_purchase_order.'
            in instructions
        )


def test_citation_selection_order_fallback_and_cap():
    records = [
        SeenRecord("PURCHASE_ORDER", uuid.uuid4(), f"PO-{i}", "Supplier")
        for i in range(25)
    ]
    answer = "PO-3 then PO-1"
    cited = select_citations(records, answer)
    assert [x.number for x in cited] == ["PO-3", "PO-1"]
    detail = [
        SeenRecord("PURCHASE_ORDER", uuid.uuid4(), "PO-D", "Supplier", True),
        SeenRecord("ITEM", uuid.uuid4(), "I-1", "Item"),
    ]
    assert [x.number for x in select_citations(detail, "no numbers")] == ["PO-D"]
    many = [
        SeenRecord("PURCHASE_ORDER", uuid.uuid4(), f"X{i}", None) for i in range(30)
    ]
    answer = " ".join(f"X{i}" for i in range(30))
    assert len(select_citations(many, answer)) == 20


def test_openai_compatible_model_through_fake_model(settings):
    calls = []

    def handler(request):
        calls.append(
            (request.method, request.url.path, request.headers.get("authorization"))
        )
        if request.url.path == f"/api/workspaces/{TENANT}/entities/{ENTITY}":
            return httpx2.Response(200, json=workspace_response())
        if request.url.path.endswith("/procurement/purchase-orders"):
            return httpx2.Response(200, json={"items": [po_row()]})
        return httpx2.Response(404, json={})

    http_client = httpx2.AsyncClient(
        transport=httpx2.ASGITransport(app=fake_model_app),
        base_url="http://fake-model.test",
    )
    provider = OpenAIProvider(
        base_url="http://fake-model.test/v1", api_key="unused", http_client=http_client
    )
    model = OpenAIChatModel("fake-model", provider=provider)
    app = create_app(settings, model=model, erp_transport=httpx2.MockTransport(handler))
    client = TestClient(app)
    payload = run_payload(
        permissions=["procurement.read"],
        readableEndpoints=["GetEntityWorkspaceDetail", "ListPurchaseOrders"],
    )
    response = client.post(
        "/v1/runs", json=payload, headers={"X-Athera-Service-Key": SERVICE_KEY}
    )
    assert response.status_code == 200
    assert response.json()["answer"].startswith(
        "Fake model: found 1 purchase order(s). First: PO-2026-0001"
    )
    po_gets = [x for x in calls if x[1].endswith("/procurement/purchase-orders")]
    assert len(po_gets) == 1
    assert po_gets[0][2] == "AtheraRun unit-test-run-token"


def test_detail_read_upgrades_duplicate_list_citation():
    from athera_assistant.citations import CitationRecorder

    rid = uuid.uuid4()
    recorder = CitationRecorder()
    recorder.record("PURCHASE_ORDER", rid, "PO-DUP", "Supplier", detail_read=False)
    recorder.record("PURCHASE_ORDER", rid, "PO-DUP", "Supplier", detail_read=True)
    assert len(recorder.records) == 1
    assert recorder.records[0].detail_read is True
    assert [x.number for x in select_citations(recorder.records, "no number")] == [
        "PO-DUP"
    ]


def test_citation_number_matching_uses_alphanumeric_boundaries():
    order_one = SeenRecord("PURCHASE_ORDER", uuid.uuid4(), "PO-2026-0001", "Supplier")
    order_ten = SeenRecord("PURCHASE_ORDER", uuid.uuid4(), "PO-2026-00010", "Supplier")
    assert select_citations([order_one], "PO-2026-00010") == []
    assert [
        x.number for x in select_citations([order_one, order_ten], "PO-2026-00010")
    ] == ["PO-2026-00010"]
    item = SeenRecord("ITEM", uuid.uuid4(), "A1", "Item")
    assert select_citations([item], "BA12") == []
    assert [x.number for x in select_citations([item], "A1")] == ["A1"]


def test_revision_shape_uses_current_approved_revision_id_or_highest_number():
    from athera_assistant.tools.procurement import shape_purchase_order

    rows = [
        {"revisionId": "rev-low", "revisionNumber": 1, "status": "APPROVED"},
        {"revisionId": "rev-high", "revisionNumber": 2, "status": "DRAFT"},
    ]
    shaped = shape_purchase_order(
        {"currentApprovedRevisionId": "rev-low", "revisions": rows}, {}
    )
    assert shaped["revisions"] == [rows[0]]
    shaped = shape_purchase_order(
        {"currentApprovedRevisionId": None, "revisions": rows}, {}
    )
    assert shaped["revisions"] == [rows[1]]


def test_fulfillment_shape_filters_caps_and_wraps_groups():
    from athera_assistant.tools.sales import shape_fulfillment

    wanted = str(uuid.uuid4())
    other = str(uuid.uuid4())
    row = {
        "salesOrderId": wanted,
        "salesOrderNumber": "SO-1",
        "reservationNumber": "RSV-1",
        "itemCode": "I",
        "remainingReservedBaseQuantity": "1",
        "status": "ACTIVE",
        "createdAtUtc": "2026-01-01T00:00:00Z",
    }
    payload = {
        "reservations": [row, dict(row, salesOrderId=other)],
        "pickOrders": [],
        "shipments": [],
    }
    shaped = shape_fulfillment(payload, {"sales_order_id": wanted})
    assert shaped["reservations"]["total"] == 1
    assert shaped["reservations"]["truncated"] is False
    assert shaped["reservations"]["items"][0]["salesOrderNumber"] == "SO-1"
    assert shaped["pickOrders"] == {"items": [], "total": 0, "truncated": False}
    assert shaped["shipments"] == {"items": [], "total": 0, "truncated": False}


def test_nonmodel_intake_specs_match_openapi():
    from athera_assistant.tools.registry import (
        ATTACHMENT_CONTENT_SPEC,
        SALES_REFERENCE_SPEC,
    )

    for spec in (ATTACHMENT_CONTENT_SPEC, SALES_REFERENCE_SPEC):
        path, _operation = operation_for(spec.endpoint_name)
        assert spec.path_template == path
