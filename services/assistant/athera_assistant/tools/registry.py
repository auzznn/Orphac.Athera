from athera_assistant.tools import (
    approvals,
    catalog,
    inventory,
    partners,
    procurement,
    receiving,
    sales,
)
from athera_assistant.tools.spec import ToolSpec

WORKSPACE_SPEC = ToolSpec(
    name="get_entity_workspace",
    description="",
    endpoint_name="GetEntityWorkspaceDetail",
    path_template="/api/workspaces/{tenantId}/entities/{entityId}",
    arguments=(),
    query_map={},
    permissions=frozenset(),
    projection={},
)

TOOLS: tuple[ToolSpec, ...] = (
    *partners.SPECS,
    *catalog.SPECS,
    *procurement.SPECS,
    *receiving.SPECS,
    *inventory.SPECS,
    *sales.SPECS,
    *approvals.SPECS,
)
REGISTERED_SPECS = (*TOOLS, WORKSPACE_SPEC)
TOOL_MAP = {tool.name: tool for tool in TOOLS}
