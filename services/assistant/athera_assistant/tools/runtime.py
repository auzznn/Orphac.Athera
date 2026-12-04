import logging
from typing import Any
from uuid import UUID

from pydantic_ai import RunContext

from athera_assistant.tools.deps import ToolDeps
from athera_assistant.tools.spec import ToolSpec

logger = logging.getLogger("athera_assistant")


def project(value: Any, spec: dict[str, Any]) -> Any:
    if isinstance(value, list):
        return [project(item, spec) for item in value]
    if not isinstance(value, dict):
        return value
    out: dict[str, Any] = {}
    for key, child in spec.items():
        if key not in value:
            continue
        item = value[key]
        if child is True:
            out[key] = item
        elif isinstance(child, dict):
            out[key] = project(item, child)
    return out


def first_present(row: dict[str, Any], keys: tuple[str, ...]) -> Any:
    for key in keys:
        if row.get(key):
            return row[key]
    return None


def synthesize_number(spec: ToolSpec, row: dict[str, Any]) -> dict[str, Any]:
    number = first_present(row, spec.number_keys)
    if number is None:
        return row
    return dict(row) | {"number": number}


def record_citation(
    spec: ToolSpec, row: dict[str, Any], ctx: RunContext[ToolDeps], *, detail: bool
) -> None:
    if not spec.citation_type or not spec.citation_id:
        return
    label = first_present(row, spec.citation_label)
    if label is None and "supplierName" in row:
        label = row.get("supplierName")
    if label is None and "customerName" in row:
        label = row.get("customerName")
    ctx.deps.recorder.record(
        spec.citation_type,
        row.get(spec.citation_id),
        first_present(row, spec.citation_number),
        label,
        detail_read=detail,
    )


def normalized_query(spec: ToolSpec, query: dict[str, Any] | None) -> dict[str, Any]:
    out: dict[str, Any] = {}
    for argument, value in (query or {}).items():
        if value is None:
            continue
        allowed = (spec.argument_values or {}).get(argument)
        if allowed is not None:
            value = str(value).strip().upper()
            if value not in allowed:
                return {"error": "invalid_argument"}
        out[spec.query_map.get(argument, argument)] = value
    return out


async def read(
    ctx: RunContext[ToolDeps],
    spec: ToolSpec,
    *,
    path: dict[str, UUID] | None = None,
    query: dict[str, Any] | None = None,
    arguments: dict[str, Any] | None = None,
) -> dict[str, Any]:
    mapped_query = normalized_query(spec, query)
    if "error" in mapped_query:
        return mapped_query
    status, payload, elapsed = await ctx.deps.erp.get(spec, path or {}, mapped_query)
    logger.info(
        "erp_read run_id=%s tool=%s status=%s duration_ms=%.1f",
        ctx.deps.run_id,
        spec.name,
        status,
        elapsed * 1000,
    )
    if not isinstance(payload, dict) or "error" in payload:
        return payload if isinstance(payload, dict) else {"error": "unavailable"}

    shape_arguments = arguments
    if shape_arguments is None:
        shape_arguments = dict(query or {}) | dict(path or {})
    if spec.shape is not None:
        payload = spec.shape(payload, shape_arguments)

    if spec.shape_final:
        citation_rows = payload.pop("_citation_rows", [])
        for row in citation_rows:
            if isinstance(row, dict):
                record_citation(spec, row, ctx, detail=True)
        return payload

    if spec.list_key:
        rows = payload.get(spec.list_key, [])
        if not isinstance(rows, list):
            rows = []
        total_value = payload.get("totalCount", len(rows))
        total = total_value if isinstance(total_value, int) else len(rows)
        cut = rows[: spec.cap or 25]
        projected_rows = []
        for original in cut:
            if not isinstance(original, dict):
                continue
            row = synthesize_number(spec, original)
            record_citation(spec, row, ctx, detail=False)
            projected = project(row, spec.projection)
            if "number" in row:
                projected["number"] = row["number"]
            projected_rows.append(projected)
        result = {key: payload[key] for key in spec.pass_through if key in payload}
        return result | {
            "items": projected_rows,
            "total": total,
            "truncated": total > len(cut),
        }

    data = synthesize_number(spec, payload)
    record_citation(spec, data, ctx, detail=True)
    result = project(data, spec.projection)
    if isinstance(result, dict) and "number" in data:
        result["number"] = data["number"]
    return result if isinstance(result, dict) else {"error": "unavailable"}
