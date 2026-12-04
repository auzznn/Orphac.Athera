import argparse
import json
import time
import uuid

import uvicorn
from fastapi import FastAPI, Request

app = FastAPI()


@app.get("/v1/models")
async def models() -> dict[str, object]:
    return {
        "object": "list",
        "data": [
            {"id": "fake-model", "object": "model", "created": 0, "owned_by": "athera"}
        ],
    }


@app.post("/v1/chat/completions")
async def chat_completions(request: Request) -> dict[str, object]:
    body = await request.json()
    messages = body.get("messages", [])
    tools = body.get("tools", [])
    last = messages[-1] if messages else {}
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
    return {
        "id": "chatcmpl-fake-" + uuid.uuid4().hex,
        "object": "chat.completion",
        "created": int(time.time()),
        "model": body.get("model", "fake-model"),
        "choices": [
            {"index": 0, "message": assistant_message, "finish_reason": "stop"}
        ],
        "usage": {"prompt_tokens": 10, "completion_tokens": 5, "total_tokens": 15},
    }


def main() -> None:
    parser = argparse.ArgumentParser()
    parser.add_argument("--port", type=int, default=5320)
    args = parser.parse_args()
    uvicorn.run(app, host="127.0.0.1", port=args.port, log_level="warning")


if __name__ == "__main__":
    main()
