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
ATTACHMENT_CONTENT_SPEC = ToolSpec(
    name="get_assistant_attachment_content",
    description="",
    endpoint_name="GetAssistantAttachmentContent",
    path_template="/api/workspaces/{tenantId}/entities/{entityId}/assistant/attachments/{attachmentId}/content",
    arguments=(),
    query_map={},
    permissions=frozenset(),
    projection={},
)

SALES_REFERENCE_SPEC = ToolSpec(
    name="get_sales_orders_reference_data",
    description="",
    endpoint_name="GetSalesOrdersReferenceData",
    path_template="/api/workspaces/{tenantId}/entities/{entityId}/sales-orders/reference-data",
    arguments=(),
    query_map={},
    permissions=frozenset(),
    projection={},
)

REGISTERED_SPECS = (
    *TOOLS,
    WORKSPACE_SPEC,
    ATTACHMENT_CONTENT_SPEC,
    SALES_REFERENCE_SPEC,
)
TOOL_MAP = {tool.name: tool for tool in TOOLS}
