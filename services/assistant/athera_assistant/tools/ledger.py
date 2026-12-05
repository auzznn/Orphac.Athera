import datetime
from typing import Any
from uuid import UUID

from pydantic_ai import RunContext

from athera_assistant.tools.deps import ToolDeps
from athera_assistant.tools.runtime import project, read
from athera_assistant.tools.spec import ToolSpec, scalar

PERMISSIONS = frozenset(
    {"finance.read", "finance.config.manage", "finance.journal.post"}
)

PERIOD = scalar(
    "periodId",
    "periodCode",
    "fiscalYear",
    "periodNumber",
    "startDate",
    "endDate",
    "status",
    "apLocked",
    "arLocked",
    "allLocked",
)


def shape_periods(payload: dict[str, Any], _: dict[str, Any]) -> dict[str, Any]:
    rows = payload.get("items", [])
    if not isinstance(rows, list):
        rows = []
    cut = rows[:40]
    return {
        "items": project(cut, PERIOD),
        "total": len(rows),
        "truncated": len(rows) > len(cut),
    }


async def list_financial_periods(ctx: RunContext[ToolDeps]) -> dict[str, Any]:
    return await read(ctx, LIST_FINANCIAL_PERIODS)


LIST_FINANCIAL_PERIODS = ToolSpec(
    "list_financial_periods",
    "Financial periods with their status.",
    "ListFinancialPeriods",
    "/api/workspaces/{tenantId}/entities/{entityId}/finance/periods",
    (),
    {},
    PERMISSIONS,
    PERIOD,
    "items",
    40,
    area="general ledger",
    function=list_financial_periods,
    shape=shape_periods,
    shape_final=True,
)

ACCOUNT = scalar(
    "accountId",
    "accountCode",
    "name",
    "accountType",
    "status",
)


def shape_accounts(payload: dict[str, Any], _: dict[str, Any]) -> dict[str, Any]:
    rows = payload.get("items", [])
    if not isinstance(rows, list):
        rows = []
    cut = rows[:60]
    return {
        "items": project(cut, ACCOUNT),
        "total": len(rows),
        "truncated": len(rows) > len(cut),
    }


async def list_gl_accounts(
    ctx: RunContext[ToolDeps], type: str | None = None
) -> dict[str, Any]:
    return await read(ctx, LIST_GL_ACCOUNTS, query={"type": type})


LIST_GL_ACCOUNTS = ToolSpec(
    "list_gl_accounts",
    "Chart of accounts: code, name and type. Use it to find an account before reading its ledger.",
    "ListGlAccounts",
    "/api/workspaces/{tenantId}/entities/{entityId}/finance/accounts",
    ("type",),
    {"type": "type"},
    PERMISSIONS,
    ACCOUNT,
    "items",
    60,
    area="general ledger",
    function=list_gl_accounts,
    shape=shape_accounts,
    shape_final=True,
)

LEDGER_ENTRY = scalar(
    "journalId",
    "journalNumber",
    "postingDate",
    "entryKind",
    "description",
    "debitAmount",
    "creditAmount",
    "runningBalance",
)


def shape_ledger(payload: dict[str, Any], _: dict[str, Any]) -> dict[str, Any]:
    rows = payload.get("entries", [])
    if not isinstance(rows, list):
        rows = []
    cut = rows[-40:]
    citation_rows = [r for r in cut if isinstance(r, dict)]
    return {
        "accountId": payload.get("accountId"),
        "accountCode": payload.get("accountCode"),
        "accountName": payload.get("accountName"),
        "entries": {
            "items": project(cut, LEDGER_ENTRY),
            "total": len(rows),
            "truncated": len(rows) > len(cut),
        },
        "_citation_rows": citation_rows,
    }


async def get_account_ledger(
    ctx: RunContext[ToolDeps],
    account_id: UUID,
    from_date: datetime.date | None = None,
    to_date: datetime.date | None = None,
) -> dict[str, Any]:
    return await read(
        ctx,
        GET_ACCOUNT_LEDGER,
        path={"accountId": account_id},
        query={
            "fromDate": from_date.isoformat() if from_date else None,
            "toDate": to_date.isoformat() if to_date else None,
        },
    )


GET_ACCOUNT_LEDGER = ToolSpec(
    "get_account_ledger",
    "Posted entries of one ledger account between two dates.",
    "GetAccountLedgerDrilldown",
    "/api/workspaces/{tenantId}/entities/{entityId}/reports/accounts/{accountId}/ledger",
    ("account_id", "from_date", "to_date"),
    {"from_date": "fromDate", "to_date": "toDate"},
    PERMISSIONS,
    {
        "accountId": True,
        "accountCode": True,
        "accountName": True,
        "entries": LEDGER_ENTRY,
    },
    citation_type="JOURNAL",
    citation_id="journalId",
    citation_number=("journalNumber",),
    citation_label=("description",),
    area="general ledger",
    function=get_account_ledger,
    shape=shape_ledger,
    shape_final=True,
    number_keys=("journalNumber",),
)

JOURNAL = scalar(
    "journalId",
    "journalNumber",
    "periodCode",
    "entryKind",
    "postingDate",
    "description",
    "sourceModule",
    "totalDebit",
    "totalCredit",
    "lineCount",
)


def shape_journals(payload: dict[str, Any], _: dict[str, Any]) -> dict[str, Any]:
    rows = payload.get("items", [])
    if not isinstance(rows, list):
        rows = []
    total = payload.get("totalCount", len(rows))
    cut = rows[:25]
    citation_rows = [r for r in cut if isinstance(r, dict)]
    return {
        "items": project(cut, JOURNAL),
        "total": total if isinstance(total, int) else len(rows),
        "truncated": (total if isinstance(total, int) else len(rows)) > len(cut),
        "_citation_rows": citation_rows,
    }


async def list_journals(
    ctx: RunContext[ToolDeps], period_id: UUID | None = None, query: str | None = None
) -> dict[str, Any]:
    return await read(ctx, LIST_JOURNALS, query={"periodId": period_id, "q": query})


LIST_JOURNALS = ToolSpec(
    "list_journals",
    "Posted journals, optionally for one period or matching a text.",
    "ListJournals",
    "/api/workspaces/{tenantId}/entities/{entityId}/finance/journals",
    ("period_id", "query"),
    {"period_id": "periodId", "query": "q"},
    PERMISSIONS,
    JOURNAL,
    "items",
    25,
    "JOURNAL",
    "journalId",
    ("journalNumber",),
    ("description",),
    area="general ledger",
    function=list_journals,
    shape=shape_journals,
    shape_final=True,
    number_keys=("journalNumber",),
)

JOURNAL_LINE = scalar(
    "lineNumber",
    "accountId",
    "accountCode",
    "accountName",
    "debitAmount",
    "creditAmount",
)
JOURNAL_DETAIL = scalar(
    "journalId",
    "journalNumber",
    "periodCode",
    "entryKind",
    "postingDate",
    "currencyCode",
    "description",
    "sourceModule",
    "totalDebit",
    "totalCredit",
)


async def get_journal(ctx: RunContext[ToolDeps], journal_id: UUID) -> dict[str, Any]:
    return await read(ctx, GET_JOURNAL, path={"journalId": journal_id})


GET_JOURNAL = ToolSpec(
    "get_journal",
    "Read one posted journal with its lines.",
    "GetJournalDetail",
    "/api/workspaces/{tenantId}/entities/{entityId}/finance/journals/{journalId}",
    ("journal_id",),
    {},
    PERMISSIONS,
    JOURNAL_DETAIL | {"lines": JOURNAL_LINE},
    citation_type="JOURNAL",
    citation_id="journalId",
    citation_number=("journalNumber",),
    citation_label=("description",),
    area="general ledger",
    function=get_journal,
    number_keys=("journalNumber",),
)

SPECS = (
    LIST_FINANCIAL_PERIODS,
    LIST_GL_ACCOUNTS,
    GET_ACCOUNT_LEDGER,
    LIST_JOURNALS,
    GET_JOURNAL,
)
