import argparse
import asyncio
import json
import time
import uuid

import uvicorn
from fastapi import FastAPI, Request
from fastapi.responses import StreamingResponse

app = FastAPI()


@app.get("/v1/models")
async def models() -> dict[str, object]:
    return {
        "object": "list",
        "data": [
            {"id": "fake-model", "object": "model", "created": 0, "owned_by": "athera"}
        ],
    }


FIXTURE_EXTRACTION = json.dumps(
    {
        "documentType": "purchase_order",
        "buyerName": "PT Graha Ritel Nusantara",
        "supplierName": "PT Nusantara Distribusi Jakarta",
        "poNumber": "GRN/PO/2026/1207",
        "poDate": "5 Desember 2026",
        "requestedDeliveryDate": "19 Desember 2026",
        "paymentTerms": "30 hari setelah faktur",
        "deliveryAddress": "Gudang Distribusi Bekasi Timur Blok C-12",
        "currency": "Rp",
        "notes": "Mohon dikirim dalam satu kali pengiriman. Hubungi Ibu Ratna (021-555-0142) sebelum pengiriman.",
        "lines": [
            {
                "lineNumber": "1",
                "itemCode": "ITM-S09-VALVE-01",
                "description": "Katup Industri PN16 50mm",
                "quantity": "12",
                "unit": "PCS",
                "unitPrice": "95.000",
                "amount": "1.140.000",
            },
            {
                "lineNumber": "2",
                "itemCode": None,
                "description": "Seal silikon hidrolik industrial",
                "quantity": "40",
                "unit": "PCS",
                "unitPrice": "82.500",
                "amount": "3.300.000",
            },
            {
                "lineNumber": "3",
                "itemCode": "ITM-PKG-001",
                "description": "Karton Lipat Polos 40x30x25 cm",
                "quantity": "3",
                "unit": "BOX",
                "unitPrice": "600.000",
                "amount": "1.800.000",
            },
        ],
        "subtotal": "6.240.000",
        "taxAmount": "686.400",
        "total": "6.926.400",
    }
)


def completion(body: dict, assistant_message: dict, *, delay: float = 0):
    result = {
        "id": "chatcmpl-fake-" + uuid.uuid4().hex,
        "object": "chat.completion",
        "created": int(time.time()),
        "model": body.get("model", "fake-model"),
        "choices": [
            {"index": 0, "message": assistant_message, "finish_reason": "stop"}
        ],
        "usage": {"prompt_tokens": 10, "completion_tokens": 5, "total_tokens": 15},
    }
    if not body.get("stream"):
        return result

    async def chunks():
        header = {key: result[key] for key in ("id", "created", "model")}
        header["object"] = "chat.completion.chunk"

        def frame(delta: dict, finish: str | None = None) -> str:
            item = {"index": 0, "delta": delta, "finish_reason": finish}
            return "data: " + json.dumps({**header, "choices": [item]}) + "\n\n"

        yield frame({"role": "assistant"})
        if calls := assistant_message.get("tool_calls"):
            yield frame(
                {"tool_calls": [{"index": i, **call} for i, call in enumerate(calls)]}
            )
            yield frame({}, "tool_calls")
        else:
            text = assistant_message["content"]
            yield frame({"content": text[:24]})
            if delay:
                await asyncio.sleep(delay)
            yield frame({"content": text[24:]})
            yield frame({}, "stop")
        yield (
            "data: "
            + json.dumps({**header, "choices": [], "usage": result["usage"]})
            + "\n\n"
        )
        yield "data: [DONE]\n\n"

    return StreamingResponse(chunks(), media_type="text/event-stream")


@app.post("/v1/chat/completions")
async def chat_completions(request: Request):
    body = await request.json()
    messages = body.get("messages", [])
    tools = body.get("tools", [])
    last = messages[-1] if messages else {}
    if body.get("response_format", {}).get("type") == "json_object":
        return completion(body, {"role": "assistant", "content": FIXTURE_EXTRACTION})
    all_text = " ".join(
        str(m.get("content") or "") for m in messages if isinstance(m, dict)
    )
    if (
        last.get("role") == "user"
        and last.get("content") == "Compare the sample quantities"
    ):
        return completion(
            body,
            {
                "role": "assistant",
                "content": "Sample quantities by site:\n\n- **Jakarta**\n- Surabaya\n\n| Site | Qty |\n| --- | ---: |\n| JKT | 12 |\n| SBY | 8 |",
            },
            delay=2,
        )
    if last.get("role") == "user" and last.get("content") == "Show a slow answer":
        return completion(
            body,
            {
                "role": "assistant",
                "content": "This is a response in progress. This sentence should never be displayed after Stop.",
            },
            delay=15,
        )
    if "Attached document" in all_text and last.get("role") != "tool":
        return completion(
            body,
            {
                "role": "assistant",
                "content": "Fake model: I read the attached purchase order. Review the draft before saving.",
            },
        )
    if last.get("role") == "tool":
        try:
            content = json.loads(last.get("content") or "{}")
        except json.JSONDecodeError:
            content = {}
        items = content.get("items")
        if isinstance(items, list) and items:
            first = items[0]
            text = f"Fake model: found {len(items)} purchase order(s). First: {first.get('number')}, status {first.get('status')}, remaining {first.get('remainingOpenBaseQuantity')}."
        else:
            text = "Fake model: no purchase orders found."
        assistant_message: dict[str, object] = {"role": "assistant", "content": text}
    else:
        tool = next(
            (
                t
                for t in tools
                if t.get("function", {}).get("name") == "list_purchase_orders"
            ),
            None,
        )
        if tool:
            assistant_message = {
                "role": "assistant",
                "content": None,
                "tool_calls": [
                    {
                        "id": "call_fake_list_purchase_orders",
                        "type": "function",
                        "function": {"name": "list_purchase_orders", "arguments": "{}"},
                    }
                ],
            }
        else:
            assistant_message = {
                "role": "assistant",
                "content": "Fake model: no tools available.",
            }
    return completion(body, assistant_message)


def main() -> None:
    parser = argparse.ArgumentParser()
    parser.add_argument("--port", type=int, default=5320)
    args = parser.parse_args()
    uvicorn.run(app, host="127.0.0.1", port=args.port, log_level="warning")


if __name__ == "__main__":
    main()
