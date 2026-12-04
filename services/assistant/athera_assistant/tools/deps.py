from __future__ import annotations

from dataclasses import dataclass
from typing import TYPE_CHECKING

if TYPE_CHECKING:
    from athera_assistant.citations import CitationRecorder
    from athera_assistant.erp_client import ErpClient


@dataclass
class ToolDeps:
    run_id: str
    erp: ErpClient
    recorder: CitationRecorder
    permissions: set[str]
    readable_endpoints: set[str]
