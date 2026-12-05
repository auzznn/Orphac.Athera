import time
from decimal import Decimal
from typing import Any
from uuid import UUID

import httpx2

from athera_assistant.tools.registry import REGISTERED_SPECS
from athera_assistant.tools.spec import ToolSpec


def decimalize(value: Any) -> Any:
    if isinstance(value, Decimal):
        return str(value)
    if isinstance(value, dict):
        return {k: decimalize(v) for k, v in value.items()}
    if isinstance(value, list):
        return [decimalize(v) for v in value]
    return value


class ErpClient:
    def __init__(
        self, client: httpx2.AsyncClient, token: str, tenant_id: UUID, entity_id: UUID
    ):
        self._client = client
        self._token = token
        self._tenant_id = tenant_id
        self._entity_id = entity_id

    async def get(
        self,
        tool: ToolSpec,
        path_params: dict[str, UUID] | None = None,
        query: dict[str, object] | None = None,
    ) -> tuple[int, dict[str, Any] | list[Any] | None, float]:
        if not any(tool is registered for registered in REGISTERED_SPECS):
            raise ValueError("unregistered tool")
        values: dict[str, object] = {
            "tenantId": self._tenant_id,
            "entityId": self._entity_id,
        }
        for key, value in (path_params or {}).items():
            if not isinstance(value, UUID):
                raise TypeError("path parameters must be UUIDs")
            values[key] = value
        path = tool.path_template
        for key, value in values.items():
            marker = "{" + key + "}"
            if marker in path:
                path = path.replace(marker, str(value))
        if "{" in path:
            raise ValueError("missing path parameter")
        clean_query = {k: str(v) for k, v in (query or {}).items() if v is not None}
        started = time.perf_counter()
        try:
            response = await self._client.get(
                path,
                params=clean_query,
                headers={"Authorization": f"AtheraRun {self._token}"},
            )
        except httpx2.HTTPError:
            return 0, {"error": "unavailable"}, time.perf_counter() - started
        elapsed = time.perf_counter() - started
        if response.status_code == 403:
            return response.status_code, {"error": "forbidden"}, elapsed
        if response.status_code == 404:
            return response.status_code, {"error": "not_found"}, elapsed
        if response.status_code != 200:
            return response.status_code, {"error": "unavailable"}, elapsed
        return (
            response.status_code,
            decimalize(response.json(parse_float=Decimal)),
            elapsed,
        )

    async def get_bytes(
        self,
        tool: ToolSpec,
        path_params: dict[str, UUID] | None = None,
    ) -> tuple[int, bytes | None, float]:
        if not any(tool is registered for registered in REGISTERED_SPECS):
            raise ValueError("unregistered tool")
        values: dict[str, object] = {
            "tenantId": self._tenant_id,
            "entityId": self._entity_id,
        }
        for key, value in (path_params or {}).items():
            if not isinstance(value, UUID):
                raise TypeError("path parameters must be UUIDs")
            values[key] = value
        path = tool.path_template
        for key, value in values.items():
            marker = "{" + key + "}"
            if marker in path:
                path = path.replace(marker, str(value))
        if "{" in path:
            raise ValueError("missing path parameter")
        started = time.perf_counter()
        try:
            response = await self._client.get(
                path,
                headers={"Authorization": f"AtheraRun {self._token}"},
            )
        except httpx2.HTTPError:
            return 0, None, time.perf_counter() - started
        elapsed = time.perf_counter() - started
        if response.status_code != 200:
            return response.status_code, None, elapsed
        return response.status_code, response.content, elapsed
