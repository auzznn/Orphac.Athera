from typing import Any
from uuid import UUID

from pydantic_ai import RunContext

from athera_assistant.tools.deps import ToolDeps
from athera_assistant.tools.runtime import read
from athera_assistant.tools.spec import PARTNER_HEADER, ToolSpec, scalar


async def search_partners(
    ctx: RunContext[ToolDeps], query: str | None = None, role: str | None = None
) -> dict[str, Any]:
    return await read(ctx, SEARCH_PARTNERS, query={"query": query, "role": role})


SEARCH_PARTNERS = ToolSpec(
    "search_partners",
    "Find suppliers or customers by name or code.",
    "ListPartners",
    "/api/workspaces/{tenantId}/entities/{entityId}/partners",
    ("query", "role"),
    {"query": "q", "role": "role"},
    frozenset({"partners.read", "partners.manage"}),
    PARTNER_HEADER | scalar("updatedAtUtc"),
    "items",
    20,
    "PARTNER",
    "partnerId",
    ("partnerCode",),
    ("displayName", "legalName"),
    area="business partners",
    function=search_partners,
    argument_values={"role": frozenset({"SUPPLIER", "CUSTOMER"})},
)


async def get_partner(ctx: RunContext[ToolDeps], partner_id: UUID) -> dict[str, Any]:
    return await read(ctx, GET_PARTNER, path={"partnerId": partner_id})


GET_PARTNER = ToolSpec(
    "get_partner",
    "Read one supplier or customer: tax status, entity profile, contacts.",
    "GetPartnerDetail",
    "/api/workspaces/{tenantId}/entities/{entityId}/partners/{partnerId}",
    ("partner_id",),
    {},
    frozenset({"partners.read", "partners.manage"}),
    PARTNER_HEADER
    | {
        "currentEntityProfile": scalar(
            "legalEntityId",
            "supplierEligible",
            "customerEligible",
            "defaultPaymentTermsDays",
            "notes",
        ),
        "contacts": scalar(
            "contactName", "contactRole", "email", "phone", "isPrimary", "status"
        ),
    },
    citation_type="PARTNER",
    citation_id="partnerId",
    citation_number=("partnerCode",),
    citation_label=("displayName", "legalName"),
    area="business partners",
    function=get_partner,
)

SPECS = (SEARCH_PARTNERS, GET_PARTNER)
