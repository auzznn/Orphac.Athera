"use client";

import { useCallback, useEffect, useRef, useState } from "react";
import { RecognitionPanel } from "@/components/recognition/RecognitionPanel";
import { IntercompanyPanel } from "@/components/IntercompanyPanel";
import { ConsolidationPanel } from "@/components/ConsolidationPanel";
import { AccountingBooksPanel } from "@/components/AccountingBooksPanel";
import { TaxPeriodsPanel } from "@/components/TaxPeriodsPanel";
import { TaxRegistersPanel } from "@/components/TaxRegistersPanel";
import type { AccountingBookDto } from "@/lib/api/client";
import { FixedAssetsPanel } from "@/components/fixed-assets/FixedAssetsPanel";
import { CurrencyRatesPanel } from "@/components/CurrencyRatesPanel";
import { StandardCostPanel } from "@/components/inventory/StandardCostPanel";
import { LandedCostPanel } from "@/components/inventory/LandedCostPanel";
import { DimensionsPanel } from "@/components/DimensionsPanel";
import { OpeningBalances } from "@/components/OpeningBalances";
import { RecurringAllocationsPanel } from "@/components/RecurringAllocationsPanel";
import Link from "next/link";
import { useParams, useRouter, useSearchParams } from "next/navigation";
import {
  AlertCircle,
  ArrowLeft,
  BookOpen,
  CalendarClock,
  CheckCircle2,
  Clock,
  CornerDownRight,
  FileSpreadsheet,
  Info,
  Landmark,
  Lock,
  Plus,
  Receipt,
  RotateCcw,
  Trash2,
} from "lucide-react";
import { ScopedBoundaryError, ScopedLoadingSheet } from "@/components/ScopedBoundaryState";
import {
  AccountMappingListResponse,
  ApiProblemError,
  CloseFinancialPeriodRequest,
  closeFinancialPeriod,
  closeFiscalYear,
  createFiscalYear,
  fetchFiscalYears,
  FiscalYearDto,
  FiscalYearListResponse,
  reopenFiscalYear,
  setPeriodSoftLocks,
  createGlAccount,
  createTaxCode,
  decideTaxCode,
  EntityWorkspaceDetailResponse,
  EvaluateTaxPreviewResponse,
  evaluateTaxPreview,
  fetchAccountMappings,
  fetchEntityWorkspaceDetail,
  fetchFinancialPeriods,
  fetchGlAccounts,
  fetchJournalDetail,
  fetchJournals,
  fetchTaxCodes,
  FinancialPeriodListResponse,
  GlAccountDto,
  GlAccountListResponse,
  JournalDetailDto,
  PagedJournalsResponse,
  PagedJournalRequestsResponse,
  JournalRequestDetailDto,
  submitJournalRequest,
  submitJournalReversalRequest,
  listJournalRequests,
  getJournalRequest,
  decideJournalRequest,
  cancelJournalRequest,
  TaxCodeListResponse,
  updateGlAccount,
  upsertAccountMapping,
} from "@/lib/api/client";
import { useLocale } from "@/lib/i18n/LocaleProvider";
import { useSessionUser } from "@/components/AppShell";
import { formatIdr, formatJakartaDateTime } from "@/lib/i18n/messages";

type FinanceTab = "journals" | "coa" | "tax" | "opening" | "costing" | "fixed-assets" | "recognition" | "intercompany" | "consolidation" | "books";
const canLoadFinanceDataForPermissions = (permissions: string[]) =>
  permissions.some((p) => ["finance.read", "finance.config.manage", "finance.journal.post"].includes(p));

interface DraftLine {
  key: string;
  accountId: string;
  description: string;
  debit: string;
  credit: string;
}

const ACCOUNT_CATEGORIES = [
  "HEADER_GROUP",
  "CASH_BANK",
  "BANK_OUTBOUND_CLEARING",
  "ACCOUNTS_RECEIVABLE",
  "INVENTORY_ASSET",
  "FIXED_ASSET_CONTROL",
  "FIXED_ASSET_CONTRA",
  "UNBILLED_RECEIVABLE",
  "DEFERRED_REVENUE",
  "PREPAID_EXPENSE",
  "INTERCOMPANY_DUE_FROM",
  "INTERCOMPANY_DUE_TO",
  "TAX_RECEIVABLE",
  "GRNI_ACCRUAL",
  "ACCOUNTS_PAYABLE",
  "TAX_PAYABLE",
  "WITHHOLDING_TAX_PAYABLE",
  "EQUITY_CAPITAL",
  "SALES_REVENUE",
  "COGS_EXPENSE",
  "PURCHASE_PRICE_VARIANCE",
  "OPERATING_EXPENSE",
  "GENERAL",
] as const;

const TAX_FAMILIES = ["PPN", "PPH"] as const;
const TAX_DIRECTIONS = ["INPUT", "OUTPUT", "WITHHOLDING"] as const;
const TAX_TREATMENTS = [
  "STANDARD_TAXABLE",
  "SPECIAL_DPP_11_12",
  "ZERO_RATED",
  "EXEMPT",
  "NOT_COLLECTED_FACILITY",
  "WITHHOLDING_DEDUCTION",
] as const;

/** Parses decimal input string cleanly to integer 1/10,000 minor units without IEEE-754 float drift. */
function parseMinorTenThousandths(raw: string): bigint {
  const cleaned = raw.trim();
  const match = /^(\d+)(?:\.(\d*))?$/.exec(cleaned);
  if (!match) return 0n;
  const whole = BigInt(match[1]);
  const fracRaw = (match[2] ?? "").slice(0, 4).padEnd(4, "0");
  return whole * 10_000n + BigInt(fracRaw);
}

function BookPaging({ locale, page, total, change }: {
  locale: string; page: number; total: number; change: (page: number) => void;
}) {
  const pages = Math.ceil(total / 40);
  const id = locale === "id-ID";
  return <div className="flex items-center justify-end gap-3 text-sm">
    <button type="button" disabled={page <= 1} onClick={() => change(page - 1)} className="min-h-10 px-2 disabled:opacity-50">{id ? "Sebelumnya" : "Previous"}</button>
    <span>{page} / {pages}</span>
    <button type="button" disabled={page >= pages} onClick={() => change(page + 1)} className="min-h-10 px-2 disabled:opacity-50">{id ? "Selanjutnya" : "Next"}</button>
  </div>;
}

function PeriodStatusBadge({ status, label }: { status: string; label: string }) {
  const style =
    status === "OPEN"
      ? "bg-ok-wash text-ok"
      : status === "LOCKED"
        ? "bg-danger-wash text-danger"
        : "bg-warn-wash text-warn";

  return (
    <span className={`inline-flex items-center gap-1.5 rounded-full px-2.5 py-1 text-xs font-semibold ${style}`}>
      {status === "OPEN" ? (
        <CheckCircle2 className="h-3.5 w-3.5 shrink-0" strokeWidth={1.75} aria-hidden="true" />
      ) : status === "LOCKED" ? (
        <Lock className="h-3.5 w-3.5 shrink-0" strokeWidth={1.75} aria-hidden="true" />
      ) : (
        <Clock className="h-3.5 w-3.5 shrink-0" strokeWidth={1.75} aria-hidden="true" />
      )}
      <span>{label}</span>
    </span>
  );
}

function FinanceSheet({ tenantId, entityId }: { tenantId: string; entityId: string }) {
  const router = useRouter();
  const routerRef = useRef(router);
  const { locale, t } = useLocale();
  const user = useSessionUser();

  const [detail, setDetail] = useState<EntityWorkspaceDetailResponse | null>(null);
  const [accountsData, setAccountsData] = useState<GlAccountListResponse | null>(null);
  const [periodsData, setPeriodsData] = useState<FinancialPeriodListResponse | null>(null);
  const [fiscalYearsData, setFiscalYearsData] = useState<FiscalYearListResponse | null>(null);
  const [mappingsData, setMappingsData] = useState<AccountMappingListResponse | null>(null);
  const [taxData, setTaxData] = useState<TaxCodeListResponse | null>(null);
  const [journalsData, setJournalsData] = useState<PagedJournalsResponse | null>(null);
  const [journalsError, setJournalsError] = useState<string | null>(null);
  const [journalBook, setJournalBook] = useState<AccountingBookDto | null>(null);
  const [journalPage, setJournalPage] = useState(1);
  const [requestPage, setRequestPage] = useState(1);
  const [selectedJournal, setSelectedJournal] = useState<JournalDetailDto | null>(null);
  const [selectedJournalId, setSelectedJournalId] = useState<string | null>(null);
  const [journalRequestsData, setJournalRequestsData] = useState<PagedJournalRequestsResponse | null>(null);
  const [selectedJournalRequest, setSelectedJournalRequest] = useState<JournalRequestDetailDto | null>(null);
  const [selectedJournalRequestId, setSelectedJournalRequestId] = useState<string | null>(null);
  const [journalRequestStatusFilter, setJournalRequestStatusFilter] = useState("");
  const [journalRequestsError, setJournalRequestsError] = useState<string | null>(null);
  const [decisionNote, setDecisionNote] = useState("");
  const [decisionError, setDecisionError] = useState<string | null>(null);
  const [decisionBusy, setDecisionBusy] = useState<"approve" | "reject" | "cancel" | null>(null);
  const [submittedRequestNotice, setSubmittedRequestNotice] = useState(false);
  const [reversalRequestNotice, setReversalRequestNotice] = useState(false);

  const query = useSearchParams();
  const requestedTab = query.get("tab");
  const [activeTab, setActiveTab] = useState<FinanceTab>(
    requestedTab === "recognition" || requestedTab === "intercompany" || requestedTab === "consolidation" || requestedTab === "books" ? requestedTab : "journals",
  );
  const [loading, setLoading] = useState(true);
  const [problem, setProblem] = useState<ApiProblemError | null>(null);
  const [loadError, setLoadError] = useState<string | null>(null);
  const [reloadNonce, setReloadNonce] = useState(0);

  // Filters for journals list
  const [searchText, setSearchText] = useState("");
  const [periodFilter, setPeriodFilter] = useState("");
  const [kindFilter, setKindFilter] = useState("");

  // Journal Composer state
  const [postingDate, setPostingDate] = useState("2026-11-18");
  const [sourceEventKey, setSourceEventKey] = useState("");
  const [memo, setMemo] = useState("");
  const [draftLines, setDraftLines] = useState<DraftLine[]>(defaultDraftLines);

  function defaultDraftLines(): DraftLine[] {
    return [
      { key: "line-1", accountId: "", description: "", debit: "250000", credit: "0" },
      { key: "line-2", accountId: "", description: "", debit: "0", credit: "250000" },
    ];
  }
  const [composerError, setComposerError] = useState<{
    field: "date" | "sourceKey" | "memo" | "form";
    message: string;
  } | null>(null);
  const [composerBusy, setComposerBusy] = useState(false);
  const [autoReverseOn, setAutoReverseOn] = useState("");
  const [useAdjustmentPeriod, setUseAdjustmentPeriod] = useState(false);

  // Reversal state
  const [reversalDate, setReversalDate] = useState("2026-11-18");
  const [reversalReason, setReversalReason] = useState("");
  const [reversalError, setReversalError] = useState<{
    field: "date" | "reason" | "form";
    message: string;
  } | null>(null);
  const [reversalBusy, setReversalBusy] = useState(false);

  // New Account state
  const [newAccCode, setNewAccCode] = useState("");
  const [newAccName, setNewAccName] = useState("");
  const [newAccType, setNewAccType] = useState("EXPENSE");
  const [newAccCategory, setNewAccCategory] = useState("OPERATING_EXPENSE");
  const [newAccParentId, setNewAccParentId] = useState("");
  const [newAccAllowPosting, setNewAccAllowPosting] = useState(true);
  const [newAccControl, setNewAccControl] = useState(false);
  const [accountError, setAccountError] = useState<{
    field: "code" | "name" | "form";
    message: string;
  } | null>(null);
  const [accountTableError, setAccountTableError] = useState<string | null>(null);
  const [accountBusy, setAccountBusy] = useState(false);
  const [accountToggleBusyId, setAccountToggleBusyId] = useState<string | null>(null);

  // Mappings draft selections per purpose
  const [mappingDrafts, setMappingDrafts] = useState<Record<string, string>>({});
  const [mappingError, setMappingError] = useState<string | null>(null);
  const [mappingBusyPurpose, setMappingBusyPurpose] = useState<string | null>(null);

  // Fiscal year & period close state
  const [newFiscalYear, setNewFiscalYear] = useState("2027");
  const [fiscalYearError, setFiscalYearError] = useState<string | null>(null);
  const [fiscalYearBusy, setFiscalYearBusy] = useState<"create" | "close" | "reopen" | null>(null);
  const [selectedFiscalYear, setSelectedFiscalYear] = useState<number | null>(null);
  const [fiscalYearNote, setFiscalYearNote] = useState("");
  const [fiscalYearReopenReason, setFiscalYearReopenReason] = useState("");
  const [periodCloseError, setPeriodCloseError] = useState<string | null>(null);
  const [fiscalYearNotice, setFiscalYearNotice] = useState<string | null>(null);
  const [closeNote, setCloseNote] = useState("");
  const [closeBusyId, setCloseBusyId] = useState<string | null>(null);

  // Tax Code & Preview state
  const [newTaxCode, setNewTaxCode] = useState("");
  const [newTaxName, setNewTaxName] = useState("");
  const [newTaxFamily, setNewTaxFamily] = useState("PPN");
  const [newTaxDirection, setNewTaxDirection] = useState("INPUT");
  const [newTaxTreatment, setNewTaxTreatment] = useState("STANDARD_TAXABLE");
  const [newTaxRate, setNewTaxRate] = useState("");
  const [newTaxDppNum, setNewTaxDppNum] = useState("1");
  const [newTaxDppDen, setNewTaxDppDen] = useState("1");
  const [newTaxEffFrom, setNewTaxEffFrom] = useState("2026-01-01");
  const [newTaxEffTo, setNewTaxEffTo] = useState("");
  const [newTaxAccountId, setNewTaxAccountId] = useState("");
  const [newTaxReqEvidence, setNewTaxReqEvidence] = useState(true);
  const [newTaxEvidenceType, setNewTaxEvidenceType] = useState("");
  const [newTaxReqNpwp, setNewTaxReqNpwp] = useState(false);
  const [newTaxNote, setNewTaxNote] = useState("");
  const [taxCreateError, setTaxCreateError] = useState<{
    field: "code" | "name" | "rate" | "dppNum" | "dppDen" | "effFrom" | "form";
    message: string;
  } | null>(null);
  const [taxCreateBusy, setTaxCreateBusy] = useState(false);
  const [taxDecision, setTaxDecision] = useState<{ id: string; note: string; error?: string } | null>(null);
  const [taxDecisionBusy, setTaxDecisionBusy] = useState(false);

  const [previewTaxCodeId, setPreviewTaxCodeId] = useState("");
  const [previewGrossAmount, setPreviewGrossAmount] = useState("1000000");
  const [previewTransDate, setPreviewTransDate] = useState("2026-11-18");
  const [previewHasNpwp, setPreviewHasNpwp] = useState(true);
  const [previewEvidenceProvided, setPreviewEvidenceProvided] = useState(true);
  const [previewBusy, setPreviewBusy] = useState(false);
  const [previewError, setPreviewError] = useState<{
    field: "code" | "amount" | "date" | "form";
    message: string;
  } | null>(null);
  const [previewResult, setPreviewResult] = useState<EvaluateTaxPreviewResponse | null>(null);

  useEffect(() => {
    routerRef.current = router;
  }, [router]);

  const resolveError = useCallback(
    (err: ApiProblemError) => {
      const message = t.finance.errors[err.errorCode] ?? err.detail ?? t.login.errors.unknown;
      const accountCode =
        err.errorCode === "control_account_manual_posting_blocked"
          ? err.detail?.match(/GL account '([^']+)'/)?.[1]
          : undefined;

      return accountCode
        ? `${message} ${t.finance.errorBlockedAccount.replace("{account}", accountCode)}`
        : message;
    },
    [t.finance.errorBlockedAccount, t.finance.errors, t.login.errors.unknown],
  );

  useEffect(() => {
    let active = true;

    fetchEntityWorkspaceDetail(tenantId, entityId).then((entityRes) => {
      const permissions = entityRes.effectivePermissions;
      const canLoadFinanceData = canLoadFinanceDataForPermissions(permissions);
      if (!canLoadFinanceData && !permissions.includes("finance.journal.approve") && !permissions.includes("finance.period.approve"))
        throw { status: 403, errorCode: "finance_access_denied", title: "", detail: "" } satisfies ApiProblemError;
      return Promise.all([
        entityRes,
        canLoadFinanceData ? fetchGlAccounts(tenantId, entityId) : { items: [] },
        canLoadFinanceData ? fetchFinancialPeriods(tenantId, entityId) : { items: [] },
        canLoadFinanceData ? fetchFiscalYears(tenantId, entityId) : { items: [] },
        canLoadFinanceData ? fetchAccountMappings(tenantId, entityId) : { items: [], requiredPurposes: [] },
        canLoadFinanceData || permissions.includes("finance.period.approve") ? fetchTaxCodes(tenantId, entityId) : { items: [], governanceNotice: "" },
        canLoadFinanceData ? fetchJournals(tenantId, entityId, {
          ...(journalBook ? { bookId: journalBook.bookId } : {}),
          q: searchText,
          periodId: periodFilter || undefined,
          entryKind: kindFilter || undefined,
          page: journalPage,
          pageSize: 40,
        }).then((rows) => {
          if (active) setJournalsError(null);
          return rows;
        }).catch((err) => {
          if (!journalBook || (err as ApiProblemError).status === 401) throw err;
          if (active) setJournalsError(resolveError(err as ApiProblemError));
          return { items: [], totalCount: 0, page: 1, pageSize: 40 };
        }) : { items: [], totalCount: 0, page: 1, pageSize: 40 },
        permissions.some((p) => ["finance.read", "finance.journal.post", "finance.journal.approve"].includes(p))
          ? listJournalRequests(tenantId, entityId, {
              ...(journalBook ? { bookId: journalBook.bookId } : {}),
              status: journalRequestStatusFilter || undefined,
              page: requestPage,
              pageSize: 40,
            }).catch((err) => {
              if (active) setJournalRequestsError(resolveError(err as ApiProblemError));
              return null;
            })
          : null,
      ]);
    })
      .then(([entityRes, accRes, perRes, fyRes, mapRes, taxRes, jrnRes, reqRes]) => {
        if (!active) return;
        setDetail(entityRes);
        const permissions = entityRes.effectivePermissions;
        if (!canLoadFinanceDataForPermissions(permissions) && requestedTab !== "books" && permissions.includes("finance.period.approve")
          && !permissions.includes("finance.journal.approve")) setActiveTab((prev) => prev === "books" || prev === "tax" ? prev : "consolidation");
        setAccountsData(accRes);
        setPeriodsData(perRes);
        setFiscalYearsData(fyRes);
        setSelectedFiscalYear((prev) =>
          prev !== null && fyRes.items.some((y) => Number(y.fiscalYear) === prev)
            ? prev
            : fyRes.items[0]
              ? Number(fyRes.items[0].fiscalYear)
              : null,
        );
        setMappingsData(mapRes);
        setTaxData(taxRes);
        setJournalsData(jrnRes);
        if (reqRes) {
          if (journalBook) {
            const lastPage = Math.max(1, Math.ceil(Number(reqRes.totalCount) / 40));
            if (requestPage > lastPage) setRequestPage(lastPage);
          }
          setJournalRequestsData(reqRes);
          setJournalRequestsError(null);
        }
        setProblem(null);
        setLoadError(null);

        const postable = accRes.items.filter((a) => a.allowPosting && a.status === "ACTIVE");
        const cash = postable.find((a) => a.accountCode === "1110") ?? postable[1] ?? postable[0];
        const expense = postable.find((a) => a.accountCode === "5300") ?? postable[0];
        setDraftLines((prev) =>
          prev.map((line, idx) =>
            line.accountId
              ? line
              : {
                  ...line,
                  accountId: idx === 0 ? (expense?.accountId ?? "") : (cash?.accountId ?? ""),
                },
          ),
        );

        setMappingDrafts((prev) => {
          const next = { ...prev };
          for (const m of mapRes.items) {
            if (!next[m.purposeCode]) {
              next[m.purposeCode] = m.accountId;
            }
          }
          return next;
        });

        setPreviewTaxCodeId((prev) => {
          const activeCodes = taxRes.items.filter((x) => x.status === "ACTIVE");
          if (prev && activeCodes.some((x) => x.taxCodeId === prev)) return prev;
          return activeCodes[0]?.taxCodeId ?? "";
        });

        setSelectedJournalId((prev) => {
          if (prev && jrnRes.items.some((j) => j.journalId === prev)) return prev;
          return jrnRes.items[0]?.journalId ?? null;
        });
      })
      .catch((err) => {
        if (!active) return;
        const apiProblem = err as ApiProblemError;
        if (apiProblem.status === 401) {
          routerRef.current.replace("/login");
          return;
        }
        setProblem(apiProblem);
      })
      .finally(() => {
        if (active) setLoading(false);
      });

    return () => {
      active = false;
    };
  }, [tenantId, entityId, searchText, periodFilter, kindFilter, journalRequestStatusFilter, journalBook, journalPage, requestPage, requestedTab, reloadNonce, resolveError]);

  useEffect(() => {
    if (!selectedJournalId) {
      return;
    }

    let active = true;
    fetchJournalDetail(tenantId, entityId, selectedJournalId)
      .then((res) => {
        if (!active) return;
        setSelectedJournal(res);
        setReversalError(null);
      })
      .catch((err) => {
        if (!active) return;
        setLoadError(resolveError(err as ApiProblemError));
      });

    return () => {
      active = false;
    };
  }, [tenantId, entityId, selectedJournalId, resolveError]);

  useEffect(() => {
    if (!selectedJournalRequestId) return;
    let active = true;
    getJournalRequest(tenantId, entityId, selectedJournalRequestId)
      .then((res) => {
        if (!active) return;
        setSelectedJournalRequest(res);
        setDecisionError(null);
      })
      .catch((err) => {
        if (!active) return;
        setJournalRequestsError(resolveError(err as ApiProblemError));
      });
    return () => {
      active = false;
    };
  }, [tenantId, entityId, selectedJournalRequestId, resolveError]);

  async function handlePostJournal(e: React.FormEvent) {
    e.preventDefault();
    if (!detail) return;
    if (!postingDate) {
      setComposerError({ field: "date", message: t.finance.validation.postingDateRequired });
      return;
    }
    if (!sourceEventKey.trim()) {
      setComposerError({ field: "sourceKey", message: t.finance.validation.sourceKeyRequired });
      return;
    }
    if (!memo.trim()) {
      setComposerError({ field: "memo", message: t.finance.validation.memoRequired });
      return;
    }

    setComposerBusy(true);
    setComposerError(null);
    setSubmittedRequestNotice(false);
    try {
      const created = await submitJournalRequest(tenantId, entityId, {
        ...(journalBook ? { accountingBookId: journalBook.bookId } : {}),
        reference: sourceEventKey.trim(),
        postingDate,
        currencyCode: detail.entity.functionalCurrencyCode,
        description: memo.trim(),
        autoReverseOn: autoReverseOn || null,
        useAdjustmentPeriod,
        lines: draftLines.map((l) => ({
          accountId: l.accountId,
          description: l.description.trim() || null,
          debitAmount: journalBook ? l.debit || "0" : Number(l.debit || "0"),
          creditAmount: journalBook ? l.credit || "0" : Number(l.credit || "0"),
          partnerId: null,
          itemId: null,
          taxCodeId: null,
        })),
      });
      setSourceEventKey("");
      setMemo("");
      setAutoReverseOn("");
      setUseAdjustmentPeriod(false);
      setSelectedJournalRequestId(created.journalRequestId);
      setSelectedJournalRequest(created);
      setSubmittedRequestNotice(true);
      setReloadNonce((n) => n + 1);
    } catch (err) {
      const apiErr = err as ApiProblemError;
      const field =
        apiErr.errorCode === "period_closed" ||
        apiErr.errorCode === "period_not_found_for_date" ||
        apiErr.errorCode === "adjustment_period_date_invalid"
          ? "date"
          : apiErr.errorCode === "journal_request_reference_conflict"
            ? "sourceKey"
            : "form";
      setComposerError({ field, message: resolveError(apiErr) });
    } finally {
      setComposerBusy(false);
    }
  }

  async function handleReverseJournal(e: React.FormEvent) {
    e.preventDefault();
    if (!selectedJournal) return;
    if (!reversalDate) {
      setReversalError({ field: "date", message: t.finance.validation.reversalDateRequired });
      return;
    }
    if (!reversalReason.trim()) {
      setReversalError({ field: "reason", message: t.finance.validation.reversalReasonRequired });
      return;
    }

    setReversalBusy(true);
    setReversalError(null);
    setReversalRequestNotice(false);
    try {
      const req = await submitJournalReversalRequest(tenantId, entityId, selectedJournal.journalId, {
        reversalPostingDate: reversalDate,
        reason: reversalReason.trim(),
      });
      setReversalReason("");
      setSelectedJournalRequestId(req.journalRequestId);
      setSelectedJournalRequest(req);
      setReversalRequestNotice(true);
      setReloadNonce((n) => n + 1);
    } catch (err) {
      const apiErr = err as ApiProblemError;
      const field =
        apiErr.errorCode === "period_closed" || apiErr.errorCode === "period_not_found_for_date"
          ? "date"
          : "form";
      setReversalError({ field, message: resolveError(apiErr) });
    } finally {
      setReversalBusy(false);
    }
  }

  async function handleJournalRequestDecision(decision: "APPROVED" | "REJECTED") {
    if (!selectedJournalRequest) return;
    if (decision === "REJECTED" && !decisionNote.trim()) {
      setDecisionError(t.finance.journalRequests.rejectReasonLabel);
      return;
    }
    setDecisionBusy(decision === "APPROVED" ? "approve" : "reject");
    setDecisionError(null);
    try {
      const updated = await decideJournalRequest(tenantId, entityId, selectedJournalRequest.journalRequestId, {
        decision,
        reason: decisionNote.trim() || null,
      });
      setSelectedJournalRequest(updated);
      setDecisionNote("");
      if (updated.postedJournalId && detail && canLoadFinanceDataForPermissions(detail.effectivePermissions)) {
        setSelectedJournalId(updated.postedJournalId);
      }
      setReloadNonce((n) => n + 1);
    } catch (err) {
      setDecisionError(resolveError(err as ApiProblemError));
    } finally {
      setDecisionBusy(null);
    }
  }

  async function handleCancelJournalRequest() {
    if (!selectedJournalRequest) return;
    setDecisionBusy("cancel");
    setDecisionError(null);
    try {
      const updated = await cancelJournalRequest(tenantId, entityId, selectedJournalRequest.journalRequestId);
      setSelectedJournalRequest(updated);
      setReloadNonce((n) => n + 1);
    } catch (err) {
      setDecisionError(resolveError(err as ApiProblemError));
    } finally {
      setDecisionBusy(null);
    }
  }

  async function handleCreateAccount(e: React.FormEvent) {
    e.preventDefault();
    if (newAccCode.trim().length < 2) {
      setAccountError({ field: "code", message: t.finance.validation.accountCodeRequired });
      return;
    }
    if (!newAccName.trim()) {
      setAccountError({ field: "name", message: t.finance.validation.accountNameRequired });
      return;
    }

    setAccountBusy(true);
    setAccountError(null);
    setAccountTableError(null);
    try {
      await createGlAccount(tenantId, entityId, {
        accountCode: newAccCode.trim(),
        name: newAccName.trim(),
        accountType: newAccType,
        accountCategory: newAccCategory,
        parentAccountId: newAccParentId || null,
        allowPosting: newAccCategory !== "HEADER_GROUP" && newAccAllowPosting,
        isControlAccount: newAccControl,
      });
      setNewAccCode("");
      setNewAccName("");
      setReloadNonce((n) => n + 1);
    } catch (err) {
      const apiErr = err as ApiProblemError;
      setAccountError({
        field: apiErr.errorCode === "gl_account_code_conflict" ? "code" : "form",
        message: resolveError(apiErr),
      });
    } finally {
      setAccountBusy(false);
    }
  }

  async function handleToggleAccountStatus(account: GlAccountDto) {
    setAccountToggleBusyId(account.accountId);
    setAccountTableError(null);
    try {
      await updateGlAccount(tenantId, entityId, account.accountId, {
        name: account.name,
        accountCategory: account.accountCategory,
        parentAccountId: account.parentAccountId ?? null,
        allowPosting: account.allowPosting,
        isControlAccount: account.isControlAccount,
        status: account.status === "ACTIVE" ? "INACTIVE" : "ACTIVE",
        expectedVersion: account.version,
      });
      setReloadNonce((n) => n + 1);
    } catch (err) {
      setAccountTableError(resolveError(err as ApiProblemError));
    } finally {
      setAccountToggleBusyId(null);
    }
  }

  async function handleSaveMapping(purposeCode: string) {
    const accountId = mappingDrafts[purposeCode];
    if (!accountId) return;
    setMappingBusyPurpose(purposeCode);
    setMappingError(null);
    try {
      await upsertAccountMapping(tenantId, entityId, {
        purposeCode,
        accountId,
        notes: null,
      });
      setReloadNonce((n) => n + 1);
    } catch (err) {
      setMappingError(resolveError(err as ApiProblemError));
    } finally {
      setMappingBusyPurpose(null);
    }
  }

  async function handleCreateFiscalYear(e: React.FormEvent) {
    e.preventDefault();
    const yr = Number(newFiscalYear);
    if (!Number.isInteger(yr) || yr < 2000 || yr > 2100) {
      setFiscalYearError(t.finance.fiscalYears.yearInvalid);
      return;
    }
    setFiscalYearBusy("create");
    setFiscalYearError(null);
    try {
      await createFiscalYear(tenantId, entityId, yr);
      setSelectedFiscalYear(yr);
      setReloadNonce((n) => n + 1);
    } catch (err) {
      setFiscalYearError(resolveError(err as ApiProblemError));
    } finally {
      setFiscalYearBusy(null);
    }
  }

  async function handleCloseFiscalYear(year: number) {
    setFiscalYearBusy("close");
    setFiscalYearError(null);
    try {
      await closeFiscalYear(tenantId, entityId, year, fiscalYearNote.trim() || null);
      setFiscalYearNote("");
      setReloadNonce((n) => n + 1);
    } catch (err) {
      setFiscalYearError(resolveError(err as ApiProblemError));
    } finally {
      setFiscalYearBusy(null);
    }
  }

  async function handleReopenFiscalYear(year: number) {
    if (!fiscalYearReopenReason.trim()) {
      setFiscalYearError(t.finance.fiscalYears.reopenReasonRequired);
      return;
    }
    setFiscalYearBusy("reopen");
    setFiscalYearError(null);
    try {
      await reopenFiscalYear(tenantId, entityId, year, fiscalYearReopenReason.trim());
      setFiscalYearReopenReason("");
      setFiscalYearNotice(t.finance.fiscalYears.reopenRequested);
      setReloadNonce((n) => n + 1);
    } catch (err) {
      setFiscalYearError(resolveError(err as ApiProblemError));
    } finally {
      setFiscalYearBusy(null);
    }
  }

  async function handleSoftLock(period: { periodId: string; apLocked: boolean; arLocked: boolean; allLocked: boolean }, key: "apLocked" | "arLocked" | "allLocked") {
    setCloseBusyId(period.periodId);
    setPeriodCloseError(null);
    try {
      await setPeriodSoftLocks(tenantId, entityId, period.periodId, {
        apLocked: period.apLocked,
        arLocked: period.arLocked,
        allLocked: period.allLocked,
        [key]: !period[key],
      });
      setReloadNonce((n) => n + 1);
    } catch (err) {
      setPeriodCloseError(resolveError(err as ApiProblemError));
    } finally {
      setCloseBusyId(null);
    }
  }

  async function handleClosePeriod(periodId: string, hardLock: boolean) {
    setCloseBusyId(periodId);
    setPeriodCloseError(null);
    const body: CloseFinancialPeriodRequest = {
      note: closeNote.trim() || null,
      hardLock,
    };
    try {
      await closeFinancialPeriod(tenantId, entityId, periodId, body);
      setCloseNote("");
      setReloadNonce((n) => n + 1);
    } catch (err) {
      setPeriodCloseError(resolveError(err as ApiProblemError));
    } finally {
      setCloseBusyId(null);
    }
  }

  async function handleCreateTaxCode(e: React.FormEvent) {
    e.preventDefault();
    const rate = Number(newTaxRate);
    const dppNum = Number(newTaxDppNum);
    const dppDen = Number(newTaxDppDen);

    if (newTaxCode.trim().length < 2) {
      setTaxCreateError({ field: "code", message: t.finance.validation.taxCodeRequired });
      return;
    }
    if (!newTaxName.trim()) {
      setTaxCreateError({ field: "name", message: t.finance.validation.taxNameRequired });
      return;
    }
    if (!newTaxRate.trim() || Number.isNaN(rate) || rate < 0 || rate > 100) {
      setTaxCreateError({ field: "rate", message: t.finance.validation.taxRateInvalid });
      return;
    }
    if (!Number.isInteger(dppNum) || dppNum < 1) {
      setTaxCreateError({ field: "dppNum", message: t.finance.validation.taxDppInvalid });
      return;
    }
    if (!Number.isInteger(dppDen) || dppDen < dppNum) {
      setTaxCreateError({ field: "dppDen", message: t.finance.validation.taxDppInvalid });
      return;
    }
    if (!newTaxEffFrom) {
      setTaxCreateError({ field: "effFrom", message: t.finance.validation.taxEffDateRequired });
      return;
    }

    setTaxCreateBusy(true);
    setTaxCreateError(null);
    try {
      await createTaxCode(tenantId, entityId, {
        code: newTaxCode.trim(),
        name: newTaxName.trim(),
        taxFamily: newTaxFamily,
        direction: newTaxDirection,
        treatmentClass: newTaxTreatment,
        nominalRatePercent: rate,
        taxableBaseRatioNumerator: dppNum,
        taxableBaseRatioDenominator: dppDen,
        requiresDocumentaryEvidence: newTaxReqEvidence,
        requiresCounterpartyNpwp: newTaxReqNpwp,
        taxAccountId: newTaxAccountId || null,
        effectiveFrom: newTaxEffFrom,
        effectiveTo: newTaxEffTo || null,
        evidenceDocumentType: newTaxReqEvidence ? newTaxEvidenceType.trim() || null : null,
        statutoryReferenceNote: newTaxNote.trim() || null,
      });
      setNewTaxCode("");
      setNewTaxName("");
      setNewTaxNote("");
      setNewTaxRate("");
      setNewTaxEffTo("");
      setNewTaxEvidenceType("");
      setReloadNonce((n) => n + 1);
    } catch (err) {
      const apiErr = err as ApiProblemError;
      setTaxCreateError({
        field: apiErr.errorCode === "tax_code_conflict" ? "code" : "form",
        message: resolveError(apiErr),
      });
    } finally {
      setTaxCreateBusy(false);
    }
  }

  async function handleTaxDecision(approve: boolean) {
    if (!taxDecision?.note.trim()) return;
    setTaxDecisionBusy(true);
    try {
      await decideTaxCode(tenantId, entityId, taxDecision.id, { approve, note: taxDecision.note.trim() });
      setTaxDecision(null);
      setReloadNonce((n) => n + 1);
    } catch (err) {
      setTaxDecision({ ...taxDecision, error: resolveError(err as ApiProblemError) });
    } finally {
      setTaxDecisionBusy(false);
    }
  }

  async function handleEvaluateTaxPreview(e: React.FormEvent) {
    e.preventDefault();
    const gross = Number(previewGrossAmount);
    if (Number.isNaN(gross) || gross <= 0) {
      setPreviewResult(null);
      setPreviewError({ field: "amount", message: t.finance.validation.taxPreviewAmountInvalid });
      return;
    }
    if (!previewTransDate) {
      setPreviewResult(null);
      setPreviewError({ field: "date", message: t.finance.validation.postingDateRequired });
      return;
    }

    setPreviewBusy(true);
    setPreviewError(null);
    try {
      const res = await evaluateTaxPreview(tenantId, entityId, {
        taxCodeId: previewTaxCodeId || null,
        grossAmount: gross,
        transactionDate: previewTransDate,
        hasCounterpartyNpwp: previewHasNpwp,
        evidenceProvided: previewEvidenceProvided,
      });
      setPreviewResult(res);
    } catch (err) {
      setPreviewResult(null);
      const apiErr = err as ApiProblemError;
      const field =
        apiErr.errorCode === "explicit_tax_code_required" || apiErr.errorCode === "foreign_or_missing_tax_code"
          ? "code"
          : apiErr.errorCode === "tax_code_not_effective_on_date"
            ? "date"
            : "form";
      setPreviewError({ field, message: resolveError(apiErr) });
    } finally {
      setPreviewBusy(false);
    }
  }

  function handleTabKeyDown(e: React.KeyboardEvent, current: FinanceTab) {
    const order: FinanceTab[] = ["journals", "coa", "tax", "opening", "costing", "fixed-assets", "recognition", "intercompany"];
    if (canOpenConsolidation) order.push("consolidation");
    if (canOpenBooks) order.push("books");
    const idx = order.indexOf(current);
    let nextTab: FinanceTab | null = null;
    if (e.key === "ArrowRight") {
      nextTab = order[(idx + 1) % order.length]!;
    } else if (e.key === "ArrowLeft") {
      nextTab = order[(idx - 1 + order.length) % order.length]!;
    } else if (e.key === "Home") {
      nextTab = order[0]!;
    } else if (e.key === "End") {
      nextTab = order[order.length - 1]!;
    }

    if (nextTab) {
      e.preventDefault();
      setActiveTab(nextTab);
      document.getElementById(`tab-btn-${nextTab}`)?.focus();
    }
  }

  if (loading && !detail) {
    return <ScopedLoadingSheet />;
  }

  if (problem || !detail || !accountsData || !periodsData || !mappingsData || !taxData || !journalsData) {
    return (
      <ScopedBoundaryError
        problem={problem}
        onRetry={() => {
          setLoading(true);
          setReloadNonce((n) => n + 1);
        }}
      />
    );
  }

  const canManageConfig = detail.effectivePermissions.includes("finance.config.manage");
  const canOpenConsolidation = detail.effectivePermissions.some((p) =>
    ["finance.read", "finance.config.manage", "finance.period.approve"].includes(p));
  const canOpenBooks = canLoadFinanceDataForPermissions(detail.effectivePermissions) ||
    detail.effectivePermissions.some((p) => ["finance.journal.approve", "finance.period.approve"].includes(p));
  const canPost = detail.effectivePermissions.includes("finance.journal.post");
  const canReadJournalDetail = canLoadFinanceDataForPermissions(detail.effectivePermissions);
  const canApproveJournal = detail.effectivePermissions.includes("finance.journal.approve");
  const canApproveTax = detail.effectivePermissions.includes("finance.period.approve");
  const postableAccounts = accountsData.items.filter((a) => a.allowPosting && a.status === "ACTIVE");
  const headerAccounts = accountsData.items.filter((a) => a.accountCategory === "HEADER_GROUP");

  const draftDebitMinor = draftLines.reduce((sum, l) => sum + parseMinorTenThousandths(l.debit), 0n);
  const draftCreditMinor = draftLines.reduce((sum, l) => sum + parseMinorTenThousandths(l.credit), 0n);
  const draftDeltaMinor = draftDebitMinor > draftCreditMinor ? draftDebitMinor - draftCreditMinor : draftCreditMinor - draftDebitMinor;
  const isDraftBalanced = draftDebitMinor > 0n && draftDeltaMinor === 0n;
  function amount(value: string | number, hideZero = false) {
    if (!journalBook) return hideZero && Number(value) <= 0 ? "—" : formatIdr(value);
    if (typeof value !== "string") return "—";
    const minor = parseMinorTenThousandths(value);
    return hideZero && minor === 0n ? "—" : formatMinor(minor);
  }
  function formatMinor(minor: bigint) {
    if (!journalBook) return formatIdr(Number(minor) / 10_000);
    const decimal = locale === "id-ID" ? "," : ".";
    return `${detail!.entity.functionalCurrencyCode} ${(minor / 10_000n).toLocaleString(locale)}${decimal}${String(minor % 10_000n).padStart(4, "0")}`;
  }
  const requestStatusLabel = (status: string) =>
    status === "PENDING"
      ? t.finance.journalRequests.statusPending
      : status === "APPROVED"
        ? t.finance.journalRequests.statusApproved
        : status === "REJECTED"
          ? t.finance.journalRequests.statusRejected
          : status === "CANCELLED"
            ? t.finance.journalRequests.statusCancelled
            : status;
  const requestKindLabel = (kind: string) =>
    kind === "REVERSAL" ? t.finance.journalRequests.kindReversal : t.finance.journalRequests.kindStandard;
  const sourceModuleLabel = (sourceModule: string) => t.reports.sourceModuleLabels[sourceModule] ?? sourceModule;

  return (
    <div className="mx-auto max-w-5xl space-y-6">
      <div className="flex flex-wrap items-start justify-between gap-4 border-b border-hairline pb-4">
        <div>
          <h1 className="font-display text-2xl font-medium tracking-[-0.02em] text-ink">{t.finance.heading}</h1>
          <p className="mt-1 text-sm text-pebble">
            <span className="font-code font-semibold tabular-nums text-ink">
              {detail.tenant.code} · {detail.entity.code} · {detail.entity.functionalCurrencyCode}
            </span>
            {" — "}
            <span>{t.finance.lead}</span>
          </p>
        </div>

        <Link
          href={`/w/${tenantId}/${entityId}`}
          className="inline-flex min-h-9 shrink-0 items-center gap-1.5 rounded-sm border border-hairline bg-surface px-3 text-xs font-semibold text-ink hover:bg-canvas"
        >
          <ArrowLeft className="h-3.5 w-3.5" strokeWidth={1.75} aria-hidden="true" />
          <span>
            {t.finance.backToEntity} · <span className="font-code">{detail.entity.code}</span>
          </span>
        </Link>
      </div>

      {!canManageConfig && !canPost ? (
        <div className="flex items-start gap-2.5 rounded-sm bg-warn-wash px-3.5 py-3 text-xs text-warn">
          <Lock className="mt-0.5 h-4 w-4 shrink-0" strokeWidth={1.75} aria-hidden="true" />
          <span>{t.finance.readOnlyNotice}</span>
        </div>
      ) : null}

      <div className="flex flex-wrap items-center justify-between gap-2 rounded-sm border border-hairline bg-canvas px-4 py-2.5 text-xs text-pebble">
        <div className="flex items-start gap-2">
          <Info className="mt-0.5 h-4 w-4 shrink-0 text-pebble" strokeWidth={1.75} aria-hidden="true" />
          <span>{t.finance.governanceNotice}</span>
        </div>
        <div className="flex flex-wrap gap-1.5">
          {periodsData.items.slice(0, 3).map((p) => (
            <PeriodStatusBadge
              key={p.periodId}
              status={p.status}
              label={`${p.periodCode} · ${t.finance.periodStatusLabels[p.status] ?? p.status}`}
            />
          ))}
        </div>
      </div>

      {loadError ? (
        <div
          role="alert"
          className="flex items-start gap-2.5 rounded-sm bg-danger-wash px-3.5 py-3 text-sm text-danger"
        >
          <AlertCircle className="mt-0.5 h-4 w-4 shrink-0" strokeWidth={1.75} aria-hidden="true" />
          <span>{loadError}</span>
        </div>
      ) : null}

      <div
        role="tablist"
        aria-label={t.finance.heading}
        className="flex flex-wrap gap-x-5 border-b border-hairline"
      >
        <button
          id="tab-btn-journals"
          type="button"
          role="tab"
          aria-selected={activeTab === "journals"}
          aria-controls="panel-journals"
          onClick={() => setActiveTab("journals")}
          onKeyDown={(e) => handleTabKeyDown(e, "journals")}
          className={`-mb-px inline-flex min-h-10 items-center gap-1.5 px-1 text-[13px] font-semibold ${
            activeTab === "journals"
              ? "border-b-2 border-cobalt text-ink"
              : "border-b-2 border-transparent text-pebble hover:text-ink"
          }`}
        >
          <BookOpen className="h-3.5 w-3.5 shrink-0" strokeWidth={1.75} aria-hidden="true" />
          <span>{t.finance.tabJournals}</span>
        </button>

        <button
          id="tab-btn-coa"
          type="button"
          role="tab"
          aria-selected={activeTab === "coa"}
          aria-controls="panel-coa"
          onClick={() => setActiveTab("coa")}
          onKeyDown={(e) => handleTabKeyDown(e, "coa")}
          className={`-mb-px inline-flex min-h-10 items-center gap-1.5 px-1 text-[13px] font-semibold ${
            activeTab === "coa"
              ? "border-b-2 border-cobalt text-ink"
              : "border-b-2 border-transparent text-pebble hover:text-ink"
          }`}
        >
          <Landmark className="h-3.5 w-3.5 shrink-0" strokeWidth={1.75} aria-hidden="true" />
          <span>{t.finance.tabCoaMappings}</span>
        </button>

        <button
          id="tab-btn-tax"
          type="button"
          role="tab"
          aria-selected={activeTab === "tax"}
          aria-controls="panel-tax"
          onClick={() => setActiveTab("tax")}
          onKeyDown={(e) => handleTabKeyDown(e, "tax")}
          className={`-mb-px inline-flex min-h-10 items-center gap-1.5 px-1 text-[13px] font-semibold ${
            activeTab === "tax"
              ? "border-b-2 border-cobalt text-ink"
              : "border-b-2 border-transparent text-pebble hover:text-ink"
          }`}
        >
          <CalendarClock className="h-3.5 w-3.5 shrink-0" strokeWidth={1.75} aria-hidden="true" />
          <span>{t.finance.tabPeriodsTax}</span>
        </button>
        <button
          id="tab-btn-opening"
          type="button"
          role="tab"
          aria-selected={activeTab === "opening"}
          aria-controls="panel-opening"
          onClick={() => setActiveTab("opening")}
          onKeyDown={(e) => handleTabKeyDown(e, "opening")}
          className={`-mb-px inline-flex min-h-10 items-center gap-1.5 px-1 text-[13px] font-semibold ${
            activeTab === "opening"
              ? "border-b-2 border-cobalt text-ink"
              : "border-b-2 border-transparent text-pebble hover:text-ink"
          }`}
        >
          <FileSpreadsheet className="h-3.5 w-3.5 shrink-0" strokeWidth={1.75} aria-hidden="true" />
          <span>{locale === "id-ID" ? "Saldo Awal" : "Opening Balances"}</span>
        </button>
        <button
          id="tab-btn-costing"
          type="button"
          role="tab"
          aria-selected={activeTab === "costing"}
          aria-controls="panel-costing"
          onClick={() => setActiveTab("costing")}
          onKeyDown={(event) => handleTabKeyDown(event, "costing")}
          className={`-mb-px inline-flex min-h-10 items-center gap-1.5 px-1 text-[13px] font-semibold ${
            activeTab === "costing"
              ? "border-b-2 border-cobalt text-ink"
              : "border-b-2 border-transparent text-pebble hover:text-ink"
          }`}
        >
          <span>{locale === "id-ID" ? "Biaya Persediaan" : "Inventory Costing"}</span>
        </button>
        <button
          id="tab-btn-fixed-assets"
          type="button"
          role="tab"
          aria-selected={activeTab === "fixed-assets"}
          aria-controls="panel-fixed-assets"
          onClick={() => setActiveTab("fixed-assets")}
          onKeyDown={(event) => handleTabKeyDown(event, "fixed-assets")}
          className={`-mb-px inline-flex min-h-10 items-center gap-1.5 px-1 text-[13px] font-semibold ${
            activeTab === "fixed-assets"
              ? "border-b-2 border-cobalt text-ink"
              : "border-b-2 border-transparent text-pebble hover:text-ink"
          }`}
        >
          <span>{locale === "id-ID" ? "Aset Tetap" : "Fixed Assets"}</span>
        </button>
        <button id="tab-btn-recognition" type="button" role="tab" aria-selected={activeTab === "recognition"}
          aria-controls="panel-recognition" onClick={() => setActiveTab("recognition")}
          onKeyDown={(event) => handleTabKeyDown(event, "recognition")}
          className={`-mb-px inline-flex min-h-10 items-center gap-1.5 px-1 text-[13px] font-semibold ${activeTab === "recognition"
            ? "border-b-2 border-cobalt text-ink" : "border-b-2 border-transparent text-pebble hover:text-ink"}`}>
          {locale === "id-ID" ? "Pengakuan" : "Recognition"}
        </button>
        <button id="tab-btn-intercompany" type="button" role="tab" aria-selected={activeTab === "intercompany"}
          aria-controls="panel-intercompany" onClick={() => setActiveTab("intercompany")}
          onKeyDown={(event) => handleTabKeyDown(event, "intercompany")}
          className={`-mb-px inline-flex min-h-10 items-center gap-1.5 px-1 text-[13px] font-semibold ${activeTab === "intercompany"
            ? "border-b-2 border-cobalt text-ink" : "border-b-2 border-transparent text-pebble hover:text-ink"}`}>
          {locale === "id-ID" ? "Antar Entitas" : "Intercompany"}
        </button>
        {canOpenConsolidation && <button id="tab-btn-consolidation" type="button" role="tab" aria-selected={activeTab === "consolidation"}
          aria-controls="panel-consolidation" onClick={() => setActiveTab("consolidation")}
          onKeyDown={(event) => handleTabKeyDown(event, "consolidation")}
          className={`-mb-px inline-flex min-h-10 items-center gap-1.5 px-1 text-[13px] font-semibold ${activeTab === "consolidation"
            ? "border-b-2 border-cobalt text-ink" : "border-b-2 border-transparent text-pebble hover:text-ink"}`}>
          {locale === "id-ID" ? "Konsolidasi" : "Consolidation"}
        </button>}
        {canOpenBooks && <button id="tab-btn-books" type="button" role="tab" aria-selected={activeTab === "books"}
          aria-controls="panel-books" onClick={() => setActiveTab("books")}
          onKeyDown={(event) => handleTabKeyDown(event, "books")}
          className={`-mb-px min-h-10 border-b-2 px-1 text-[13px] font-semibold ${activeTab === "books"
            ? "border-cobalt text-ink" : "border-transparent text-pebble hover:text-ink"}`}>
          {locale === "id-ID" ? "Multi-buku" : "Multi-book"}
        </button>}
      </div>

      {activeTab === "books" && canOpenBooks && (
        <div id="panel-books" role="tabpanel" aria-labelledby="tab-btn-books">
          <AccountingBooksPanel key={entityId} tenantId={tenantId} entityId={entityId} permissions={detail.effectivePermissions}
            onOpenJournals={(book) => {
              if (book?.bookId !== journalBook?.bookId) {
                setJournalBook(book); setJournalPage(1); setRequestPage(1);
                setJournalsData({ items: [], totalCount: 0, page: 1, pageSize: 40 });
                setJournalRequestsData(null); setSelectedJournal(null); setSelectedJournalId(null);
                setSelectedJournalRequest(null); setSelectedJournalRequestId(null);
                setSubmittedRequestNotice(false); setReversalRequestNotice(false);
                setSourceEventKey(""); setMemo(""); setAutoReverseOn(""); setUseAdjustmentPeriod(false);
                setPostingDate("2026-11-18"); setDraftLines(defaultDraftLines()); setComposerError(null);
                setReversalDate("2026-11-18"); setReversalReason(""); setReversalError(null);
                setDecisionNote(""); setDecisionError(null);
                setSearchText(""); setKindFilter(""); setPeriodFilter(""); setJournalRequestStatusFilter("");
                setJournalsError(null); setJournalRequestsError(null);
              }
              setActiveTab("journals");
            }} />
        </div>
      )}

      {activeTab === "consolidation" && canOpenConsolidation && (
        <div id="panel-consolidation" role="tabpanel" aria-labelledby="tab-btn-consolidation">
          <ConsolidationPanel key={entityId} tenantId={tenantId} entityId={entityId} actor={user.userId}
            permissions={detail.effectivePermissions} />
        </div>
      )}

      {activeTab === "intercompany" && (
        <div id="panel-intercompany" role="tabpanel" aria-labelledby="tab-btn-intercompany">
          <IntercompanyPanel key={entityId} tenantId={tenantId} entityId={entityId} actor={user.userId}
            currency={detail.entity.functionalCurrencyCode} />
        </div>
      )}

      {activeTab === "recognition" && (
        <div id="panel-recognition" role="tabpanel" aria-labelledby="tab-btn-recognition">
          <RecognitionPanel key={entityId} tenantId={tenantId} entityId={entityId} actor={user.userId}
            currency={detail.entity.functionalCurrencyCode} permissions={detail.effectivePermissions} periods={periodsData.items} />
        </div>
      )}

      {activeTab === "fixed-assets" && (
        <div id="panel-fixed-assets" role="tabpanel" aria-labelledby="tab-btn-fixed-assets">
          <FixedAssetsPanel key={entityId} tenantId={tenantId} entityId={entityId} actor={user.userId}
            currency={detail.entity.functionalCurrencyCode} permissions={detail.effectivePermissions} accounts={accountsData.items} />
        </div>
      )}

      {activeTab === "costing" && (
        <div id="panel-costing" role="tabpanel" aria-labelledby="tab-btn-costing" className="space-y-4">
          <div className="rounded-md border border-hairline bg-surface">
            <StandardCostPanel tenantId={tenantId} entityId={entityId} currency={detail.entity.functionalCurrencyCode}
              canPrepare={false} canApprove={canApproveJournal} />
          </div>
          <LandedCostPanel tenantId={tenantId} entityId={entityId} currency={detail.entity.functionalCurrencyCode}
            canPrepare={canManageConfig} canApprove={canApproveJournal} />
        </div>
      )}

      {activeTab === "opening" && <OpeningBalances tenantId={tenantId} entityId={entityId} actor={user.userId}
        accounts={accountsData.items} permissions={detail.effectivePermissions} />}

      {activeTab === "journals" ? (
        <div id="panel-journals" role="tabpanel" aria-labelledby="tab-btn-journals" className="space-y-6">
          {journalBook && <div className="flex flex-wrap items-center justify-between gap-2 rounded-md border border-hairline bg-surface p-4">
            <h2 className="text-sm font-semibold">{locale === "id-ID" ? "Buku penyesuaian" : "Adjustment book"} · {journalBook.code} · {journalBook.name}</h2>
            <button type="button" className="min-h-10 rounded-sm border border-control px-3 text-sm" onClick={() => setActiveTab("books")}>
              {locale === "id-ID" ? "Ganti buku" : "Switch book"}
            </button>
          </div>}
          {canPost ? (
            <section className="overflow-hidden rounded-md border border-hairline bg-surface">
              <div className="flex flex-wrap items-center justify-between gap-2 border-b border-hairline bg-canvas px-4 py-2.5">
                <div className="flex items-center gap-2">
                  <FileSpreadsheet className="h-4 w-4 text-pebble" strokeWidth={1.75} aria-hidden="true" />
                  <h2 className="text-xs font-semibold text-ink">{t.finance.composerTitle}</h2>
                </div>
                <span className="inline-flex items-center gap-1.5 rounded-full bg-warn-wash px-2.5 py-1 text-xs font-semibold text-warn">
                  <Clock className="h-3.5 w-3.5 shrink-0" strokeWidth={1.75} aria-hidden="true" />
                  <span>{t.finance.draftBadge}</span>
                </span>
              </div>

              <form onSubmit={handlePostJournal} noValidate className="space-y-4 p-4">
                <div className="grid grid-cols-1 gap-4 sm:grid-cols-12">
                  <div className="sm:col-span-3">
                    <label htmlFor="journal-date" className="block text-xs font-semibold text-pebble">
                      {t.finance.postingDateLabel}
                    </label>
                    <input
                      id="journal-date"
                      type="date"
                      value={postingDate}
                      onChange={(e) => {
                        setPostingDate(e.target.value);
                        if (composerError) setComposerError(null);
                      }}
                      aria-invalid={composerError?.field === "date"}
                      aria-describedby={composerError?.field === "date" ? "composer-error" : undefined}
                      className={`font-code mt-1.5 h-10 w-full rounded-sm border bg-surface px-3 text-sm tabular-nums text-ink ${
                        composerError?.field === "date"
                          ? "border-danger"
                          : "border-control"
                      }`}
                    />
                  </div>

                  <div className="sm:col-span-4">
                    <label htmlFor="journal-source-key" className="block text-xs font-semibold text-pebble">
                      {t.finance.journalRequests.referenceLabel}
                    </label>
                    <input
                      id="journal-source-key"
                      type="text"
                      value={sourceEventKey}
                      onChange={(e) => {
                        setSourceEventKey(e.target.value);
                        if (composerError) setComposerError(null);
                      }}
                      placeholder={t.finance.journalRequests.referencePlaceholder}
                      aria-invalid={composerError?.field === "sourceKey"}
                      aria-describedby={composerError?.field === "sourceKey" ? "composer-error" : undefined}
                      className={`font-code mt-1.5 h-10 w-full rounded-sm border bg-surface px-3 text-sm text-ink ${
                        composerError?.field === "sourceKey"
                          ? "border-danger"
                          : "border-control"
                      }`}
                    />
                  </div>

                  <div className="sm:col-span-5">
                    <label htmlFor="journal-memo" className="block text-xs font-semibold text-pebble">
                      {t.finance.memoLabel}
                    </label>
                    <input
                      id="journal-memo"
                      type="text"
                      value={memo}
                      onChange={(e) => {
                        setMemo(e.target.value);
                        if (composerError) setComposerError(null);
                      }}
                      placeholder={t.finance.memoPlaceholder}
                      aria-invalid={composerError?.field === "memo"}
                      aria-describedby={composerError?.field === "memo" ? "composer-error" : undefined}
                      className={`mt-1.5 h-10 w-full rounded-sm border bg-surface px-3 text-sm text-ink ${
                        composerError?.field === "memo"
                          ? "border-danger"
                          : "border-control"
                      }`}
                    />
                  </div>
                </div>

                <div className="grid grid-cols-1 gap-4 sm:grid-cols-12">
                  <div className="sm:col-span-4">
                    <label htmlFor="journal-auto-reverse" className="block text-xs font-semibold text-pebble">
                      {t.finance.journalRequests.autoReverseLabel}
                    </label>
                    <input
                      id="journal-auto-reverse"
                      type="date"
                      value={autoReverseOn}
                      onChange={(e) => setAutoReverseOn(e.target.value)}
                      aria-describedby="journal-auto-reverse-hint"
                      className="font-code mt-1.5 h-10 w-full rounded-sm border border-control bg-surface px-3 text-sm tabular-nums text-ink"
                    />
                    <p id="journal-auto-reverse-hint" className="mt-1 text-xs leading-relaxed text-pebble">
                      {t.finance.journalRequests.autoReverseHint}
                    </p>
                  </div>
                  <div className="sm:col-span-8">
                    <label className="mt-6 flex items-start gap-2 text-sm text-ink">
                      <input
                        id="journal-adjustment-period"
                        type="checkbox"
                        checked={useAdjustmentPeriod}
                        onChange={(e) => setUseAdjustmentPeriod(e.target.checked)}
                        aria-describedby="journal-adjustment-period-hint"
                        className="mt-0.5 h-4 w-4"
                      />
                      <span>{t.finance.journalRequests.adjustmentPeriodLabel}</span>
                    </label>
                    <p id="journal-adjustment-period-hint" className="mt-1 text-xs leading-relaxed text-pebble">
                      {t.finance.journalRequests.adjustmentPeriodHint}
                    </p>
                  </div>
                </div>

                <div className="space-y-2.5 border-t border-hairline pt-3">
                  {draftLines.map((line, idx) => (
                    <div key={line.key} className="grid grid-cols-1 gap-2 rounded-sm border border-hairline bg-canvas p-2.5 sm:grid-cols-12">
                      <div className="sm:col-span-4">
                        <label htmlFor={`draft-acc-${idx}`} className="block text-xs font-semibold text-pebble">
                          {t.finance.lineAccountLabel} #{idx + 1}
                        </label>
                        <select
                          id={`draft-acc-${idx}`}
                          value={line.accountId}
                          onChange={(e) => {
                            const val = e.target.value;
                            setDraftLines((prev) => prev.map((x, i) => (i === idx ? { ...x, accountId: val } : x)));
                            if (composerError) setComposerError(null);
                          }}
                          className="mt-1 min-h-10 w-full rounded-sm border border-control bg-surface px-3 text-sm text-ink"
                        >
                          {postableAccounts.map((acc) => (
                            <option key={acc.accountId} value={acc.accountId}>
                              {acc.accountCode} — {acc.name}
                            </option>
                          ))}
                        </select>
                      </div>

                      <div className="sm:col-span-3">
                        <label htmlFor={`draft-desc-${idx}`} className="block text-xs font-semibold text-pebble">
                          {t.finance.lineDescLabel}
                        </label>
                        <input
                          id={`draft-desc-${idx}`}
                          type="text"
                          value={line.description}
                          onChange={(e) => {
                            const val = e.target.value;
                            setDraftLines((prev) => prev.map((x, i) => (i === idx ? { ...x, description: val } : x)));
                          }}
                          placeholder={t.finance.lineDescPlaceholder}
                          className="mt-1 min-h-10 w-full rounded-sm border border-control bg-surface px-3 text-sm text-ink"
                        />
                      </div>

                      <div className="sm:col-span-2">
                        <label htmlFor={`draft-debit-${idx}`} className="block text-xs font-semibold text-pebble">
                          {t.finance.lineDebitLabel}
                        </label>
                        <input
                          id={`draft-debit-${idx}`}
                          type="number"
                          min="0"
                          step={journalBook ? "0.0001" : "0.01"}
                          value={line.debit}
                          onChange={(e) => {
                            const val = e.target.value;
                            setDraftLines((prev) => prev.map((x, i) => (i === idx ? { ...x, debit: val } : x)));
                            if (composerError) setComposerError(null);
                          }}
                          className="font-code mt-1 min-h-10 w-full rounded-sm border border-control bg-surface px-3 text-right text-sm tabular-nums text-ink"
                        />
                      </div>

                      <div className="sm:col-span-2">
                        <label htmlFor={`draft-credit-${idx}`} className="block text-xs font-semibold text-pebble">
                          {t.finance.lineCreditLabel}
                        </label>
                        <input
                          id={`draft-credit-${idx}`}
                          type="number"
                          min="0"
                          step={journalBook ? "0.0001" : "0.01"}
                          value={line.credit}
                          onChange={(e) => {
                            const val = e.target.value;
                            setDraftLines((prev) => prev.map((x, i) => (i === idx ? { ...x, credit: val } : x)));
                            if (composerError) setComposerError(null);
                          }}
                          className="font-code mt-1 min-h-10 w-full rounded-sm border border-control bg-surface px-3 text-right text-sm tabular-nums text-ink"
                        />
                      </div>

                      <div className="flex items-end sm:col-span-1">
                        {draftLines.length > 2 ? (
                          <button
                            type="button"
                            aria-label={`${t.finance.removeLineLabel} #${idx + 1}`}
                            onClick={() => setDraftLines((prev) => prev.filter((_, i) => i !== idx))}
                            className="inline-flex h-9 w-full items-center justify-center rounded-sm border border-hairline bg-surface text-pebble hover:bg-danger-wash hover:text-danger"
                          >
                            <Trash2 className="h-3.5 w-3.5" strokeWidth={1.75} aria-hidden="true" />
                          </button>
                        ) : (
                          <span className="hidden sm:block sm:h-9 sm:w-full" aria-hidden="true" />
                        )}
                      </div>
                    </div>
                  ))}
                </div>

                <div className="flex flex-wrap items-center justify-between gap-3 rounded-sm border border-hairline bg-canvas px-3.5 py-2.5 text-xs">
                  <div className="flex flex-wrap items-center gap-4">
                    <div>
                      <span className="text-pebble">{t.finance.totalDebitLabel}: </span>
                      <span className="font-code font-semibold tabular-nums whitespace-nowrap text-ink">
                        {formatMinor(draftDebitMinor)}
                      </span>
                    </div>
                    <div>
                      <span className="text-pebble">{t.finance.totalCreditLabel}: </span>
                      <span className="font-code font-semibold tabular-nums whitespace-nowrap text-ink">
                        {formatMinor(draftCreditMinor)}
                      </span>
                    </div>
                    <div>
                      <span className="text-pebble">{t.finance.deltaLabel}: </span>
                      <span
                        data-testid="draft-balance-delta"
                        className={`font-code font-semibold tabular-nums whitespace-nowrap ${
                          "text-ink"
                        }`}
                      >
                        {formatMinor(draftDeltaMinor)}
                      </span>
                    </div>
                  </div>
                  <span
                    data-testid="draft-balance-badge"
                    className={`inline-flex items-center gap-1.5 rounded-full px-2.5 py-1 text-xs font-semibold ${
                      isDraftBalanced
                        ? "bg-ok-wash text-ok"
                        : "bg-danger-wash text-danger"
                    }`}
                  >
                    {isDraftBalanced ? (
                      <CheckCircle2 className="h-3.5 w-3.5 shrink-0" strokeWidth={1.75} aria-hidden="true" />
                    ) : (
                      <AlertCircle className="h-3.5 w-3.5 shrink-0" strokeWidth={1.75} aria-hidden="true" />
                    )}
                    <span>{isDraftBalanced ? t.finance.balancedTag : t.finance.unbalancedTag}</span>
                  </span>
                </div>

                {submittedRequestNotice ? (
                  <p role="status" className="rounded-sm bg-ok-wash px-3 py-2.5 text-xs font-medium text-ok">
                    {t.finance.journalRequests.submittedNotice}
                  </p>
                ) : null}

                {composerError ? (
                  <p id="composer-error" role="alert" className="text-xs font-medium text-danger">
                    {composerError.message}
                  </p>
                ) : null}

                <div className="flex flex-wrap items-center gap-3">
                  <button
                    type="button"
                    onClick={() =>
                      setDraftLines((prev) => [
                        ...prev,
                        {
                          key: `line-${Date.now()}-${prev.length + 1}`,
                          accountId: postableAccounts[0]?.accountId ?? "",
                          description: "",
                          debit: "0",
                          credit: "0",
                        },
                      ])
                    }
                    className="inline-flex min-h-9 items-center gap-1.5 rounded-sm border border-hairline bg-surface px-3 text-xs font-semibold text-ink hover:bg-canvas"
                  >
                    <Plus className="h-3.5 w-3.5" strokeWidth={1.75} aria-hidden="true" />
                    <span>{t.finance.addLineButton}</span>
                  </button>

                  <button
                    type="submit"
                    disabled={composerBusy}
                    className="inline-flex min-h-10 items-center rounded-sm bg-ink px-4 text-sm font-semibold text-canvas hover:bg-inkline disabled:opacity-60"
                  >
                    {composerBusy ? t.finance.postJournalBusy : t.finance.postJournalButton}
                  </button>
                </div>
              </form>
            </section>
          ) : null}

          <section className="overflow-hidden rounded-md border border-hairline bg-surface">
            <div className="flex flex-wrap items-center justify-between gap-2 border-b border-hairline bg-canvas px-4 py-2.5">
              <div>
                <h2 className="text-xs font-semibold text-ink">{t.finance.journalRequests.sectionTitle}</h2>
                <p className="mt-0.5 text-xs text-pebble">{t.finance.journalRequests.sectionLead}</p>
              </div>
              <select
                aria-label={t.finance.journalRequests.statusFilterAll}
                value={journalRequestStatusFilter}
                onChange={(e) => { setJournalRequestStatusFilter(e.target.value); setRequestPage(1); }}
                className="min-h-9 rounded-sm border border-control bg-surface px-2.5 text-xs font-medium text-ink"
              >
                <option value="">{t.finance.journalRequests.statusFilterAll}</option>
                <option value="PENDING">{t.finance.journalRequests.statusPending}</option>
                <option value="APPROVED">{t.finance.journalRequests.statusApproved}</option>
                <option value="REJECTED">{t.finance.journalRequests.statusRejected}</option>
                <option value="CANCELLED">{t.finance.journalRequests.statusCancelled}</option>
              </select>
            </div>

            {journalRequestsError ? (
              <div role="alert" className="px-4 py-6 text-sm text-danger">{journalRequestsError}</div>
            ) : !journalRequestsData ? (
              <div className="px-4 py-6 text-sm text-pebble">{t.finance.journalRequests.loading}</div>
            ) : journalRequestsData.items.length === 0 ? (
              <div className="px-4 py-8 text-center text-sm text-pebble">{t.finance.journalRequests.empty}</div>
            ) : (
              <div className="overflow-x-auto">
                <table className="block w-full border-collapse text-left text-[13px] md:table">
                  <thead className="hidden border-b border-hairline bg-canvas text-xs font-semibold text-pebble md:table-header-group">
                    <tr>
                      <th scope="col" className="px-3 py-2.5">{t.finance.journalRequests.colReference}</th>
                      <th scope="col" className="px-3 py-2.5">{t.finance.journalRequests.colKind}</th>
                      <th scope="col" className="px-3 py-2.5">{t.finance.journalRequests.colPostingDate}</th>
                      <th scope="col" className="px-3 py-2.5 text-right">{t.finance.journalRequests.colAmount}</th>
                      <th scope="col" className="px-3 py-2.5">{t.finance.journalRequests.colStatus}</th>
                      <th scope="col" className="px-3 py-2.5">{t.finance.journalRequests.colPreparer}</th>
                    </tr>
                  </thead>
                  <tbody className="block md:table-row-group">
                    {journalRequestsData.items.map((req) => (
                      <tr
                        key={req.journalRequestId}
                        className={`block border-b border-hairline p-4 last:border-b-0 md:table-row md:p-0 ${
                          selectedJournalRequestId === req.journalRequestId ? "bg-cobalt-wash" : ""
                        }`}
                      >
                        <td className="block pb-1.5 md:table-cell md:px-3 md:py-3">
                          <button
                            type="button"
                            onClick={() => setSelectedJournalRequestId(req.journalRequestId)}
                            className="font-code text-left text-xs font-semibold text-ink underline decoration-hairline underline-offset-4 hover:text-cobalt-deep"
                          >
                            {req.reference}
                          </button>
                          <div className="mt-0.5 text-xs text-pebble">{req.description}</div>
                        </td>
                        <td className="block pb-1.5 md:table-cell md:px-3 md:py-3">{requestKindLabel(req.kind)}</td>
                        <td className="font-code block pb-1.5 tabular-nums md:table-cell md:px-3 md:py-3">{req.postingDate}</td>
                        <td className="font-code block pb-1.5 text-right tabular-nums md:table-cell md:px-3 md:py-3">{amount(req.totalDebit)}</td>
                        <td className="block pb-1.5 md:table-cell md:px-3 md:py-3">
                          <span className={`inline-flex rounded-full px-2.5 py-1 text-xs font-semibold ${
                            req.status === "APPROVED"
                              ? "bg-ok-wash text-ok"
                              : req.status === "REJECTED" || req.status === "CANCELLED"
                                ? "bg-danger-wash text-danger"
                                : "bg-warn-wash text-warn"
                          }`}>
                            {requestStatusLabel(req.status)}
                          </span>
                        </td>
                        <td className="font-code block md:table-cell md:px-3 md:py-3">
                          {req.requestedByDisplayName}
                        </td>
                      </tr>
                    ))}
                  </tbody>
                </table>
              </div>
            )}
          </section>

          {journalBook && journalRequestsData && Number(journalRequestsData.totalCount) > 40 &&
            <BookPaging locale={locale} page={requestPage} total={Number(journalRequestsData.totalCount)} change={setRequestPage} />}

          {selectedJournalRequest ? (
            <section className="overflow-hidden rounded-md border border-hairline bg-surface">
              <div className="border-b border-hairline bg-canvas px-4 py-2.5">
                <h2 className="text-xs font-semibold text-ink">
                  {t.finance.journalRequests.detailTitle} — <span className="font-code">{selectedJournalRequest.reference}</span>
                </h2>
              </div>
              <div className="space-y-4 p-4">
                <div className="flex flex-wrap gap-2 text-xs">
                  <span className="rounded-full bg-warn-wash px-2.5 py-1 font-semibold text-warn">{requestStatusLabel(selectedJournalRequest.status)}</span>
                  <span className="rounded-full bg-canvas px-2.5 py-1 font-semibold text-pebble">{requestKindLabel(selectedJournalRequest.kind)}</span>
                  {selectedJournalRequest.useAdjustmentPeriod ? (
                    <span className="rounded-full border border-hairline px-2.5 py-1 font-semibold text-pebble">
                      {t.finance.journalRequests.adjustmentPeriodTag}
                    </span>
                  ) : null}
                  {canReadJournalDetail && selectedJournalRequest.postedJournalNumber ? (
                    <button
                      type="button"
                      onClick={() => selectedJournalRequest.postedJournalId && setSelectedJournalId(selectedJournalRequest.postedJournalId)}
                      className="rounded-full bg-ok-wash px-2.5 py-1 font-semibold text-ok hover:underline"
                    >
                      {t.finance.journalRequests.postedJournalLabel}: {selectedJournalRequest.postedJournalNumber}
                    </button>
                  ) : null}
                </div>

                {canApproveJournal && selectedJournalRequest.status === "PENDING" && selectedJournalRequest.requestedByUserId === user.userId ? (
                  <p role="note" className="rounded-sm bg-warn-wash px-3 py-2.5 text-sm text-warn">
                    {t.finance.journalRequests.preparerSelfApprovalNotice}
                  </p>
                ) : null}

                <div>
                  <h3 className="text-xs font-semibold text-ink">{t.finance.journalRequests.linesTitle}</h3>
                  <div className="mt-2 overflow-x-auto rounded-sm border border-hairline">
                    <table className="w-full border-collapse text-left text-[13px]">
                      <thead className="border-b border-hairline bg-canvas text-xs font-semibold text-pebble">
                        <tr>
                          <th scope="col" className="px-3 py-2">{t.finance.colLineAccount}</th>
                          <th scope="col" className="px-3 py-2">{t.finance.colLineMemo}</th>
                          <th scope="col" className="px-3 py-2 text-right">{t.finance.colLineDebit}</th>
                          <th scope="col" className="px-3 py-2 text-right">{t.finance.colLineCredit}</th>
                        </tr>
                      </thead>
                      <tbody>
                        {selectedJournalRequest.lines.map((line) => (
                          <tr key={line.lineId} className="border-b border-hairline last:border-b-0">
                            <td className="px-3 py-2"><span className="font-code font-semibold">{line.accountCode}</span> {line.accountName}</td>
                            <td className="px-3 py-2 text-pebble">{line.description ?? "—"}</td>
                            <td className="font-code px-3 py-2 text-right tabular-nums">{amount(line.debitAmount, true)}</td>
                            <td className="font-code px-3 py-2 text-right tabular-nums">{amount(line.creditAmount, true)}</td>
                          </tr>
                        ))}
                      </tbody>
                    </table>
                  </div>
                </div>

                <div className="rounded-sm border border-hairline bg-canvas p-3">
                  <h3 className="text-xs font-semibold text-ink">{t.finance.journalRequests.decisionHistoryTitle}</h3>
                  <p className="mt-1.5 text-sm text-pebble">
                    {t.finance.journalRequests.preparedByLabel} {selectedJournalRequest.requestedByDisplayName} · {formatJakartaDateTime(selectedJournalRequest.requestedAtUtc, locale)}
                  </p>
                  {selectedJournalRequest.decidedAtUtc ? (
                    <p className="mt-1 text-sm text-pebble">
                      {t.finance.journalRequests.decidedByLabel} {selectedJournalRequest.decidedByDisplayName} · {formatJakartaDateTime(selectedJournalRequest.decidedAtUtc, locale)}
                      {selectedJournalRequest.decisionReason ? ` — ${selectedJournalRequest.decisionReason}` : ""}
                    </p>
                  ) : (
                    <p className="mt-1 text-sm text-pebble">{t.finance.journalRequests.noDecision}</p>
                  )}
                </div>

                {selectedJournalRequest.status === "PENDING" ? (
                  <div className="space-y-3 rounded-sm border border-hairline bg-canvas p-3">
                    <div className="grid gap-3 sm:grid-cols-2">
                      <div>
                        <label htmlFor="journal-decision-note" className="block text-xs font-semibold text-pebble">
                          {t.finance.journalRequests.approveNoteLabel}
                        </label>
                        <input
                          id="journal-decision-note"
                          type="text"
                          value={decisionNote}
                          onChange={(e) => setDecisionNote(e.target.value)}
                          maxLength={300}
                          className="mt-1 min-h-10 w-full rounded-sm border border-control bg-surface px-3 text-sm text-ink"
                        />
                      </div>
                      <div className="flex flex-wrap items-end gap-2">
                        {selectedJournalRequest.canDecide ? (
                          <>
                            <button
                              type="button"
                              disabled={decisionBusy !== null}
                              onClick={() => void handleJournalRequestDecision("APPROVED")}
                              className="inline-flex min-h-10 items-center rounded-sm bg-ink px-4 text-sm font-semibold text-canvas hover:bg-inkline disabled:opacity-60"
                            >
                              {decisionBusy === "approve" ? t.finance.journalRequests.decisionBusy : t.finance.journalRequests.approveButton}
                            </button>
                            <button
                              type="button"
                              disabled={decisionBusy !== null}
                              onClick={() => void handleJournalRequestDecision("REJECTED")}
                              className="inline-flex min-h-10 items-center rounded-sm border border-hairline bg-surface px-4 text-sm font-semibold text-danger hover:bg-danger-wash disabled:opacity-60"
                            >
                              {decisionBusy === "reject" ? t.finance.journalRequests.decisionBusy : t.finance.journalRequests.rejectButton}
                            </button>
                          </>
                        ) : null}
                        {selectedJournalRequest.canCancel ? (
                          <button
                            type="button"
                            disabled={decisionBusy !== null}
                            onClick={() => void handleCancelJournalRequest()}
                            className="inline-flex min-h-10 items-center rounded-sm border border-hairline bg-surface px-4 text-sm font-semibold text-ink hover:bg-canvas disabled:opacity-60"
                          >
                            {decisionBusy === "cancel" ? t.finance.journalRequests.cancelBusy : t.finance.journalRequests.cancelButton}
                          </button>
                        ) : null}
                      </div>
                    </div>
                    {decisionError ? <p role="alert" className="text-xs font-medium text-danger">{decisionError}</p> : null}
                  </div>
                ) : null}
              </div>
            </section>
          ) : null}

          <section className="overflow-hidden rounded-md border border-hairline bg-surface">
            <div className="flex flex-wrap items-center justify-between gap-2 border-b border-hairline bg-canvas px-4 py-2.5">
              <h2 className="text-xs font-semibold text-ink">{t.finance.ledgerTitle}</h2>
              <span className="font-code text-xs tabular-nums text-pebble">
                {Number(journalsData.totalCount)}
              </span>
            </div>

            <div className="grid grid-cols-1 gap-3 border-b border-hairline p-4 sm:grid-cols-12">
              <div className="sm:col-span-6">
                <input
                  aria-label={t.finance.searchPlaceholder}
                  type="search"
                  value={searchText}
                  onChange={(e) => { setSearchText(e.target.value); setJournalPage(1); }}
                  placeholder={t.finance.searchPlaceholder}
                  className="min-h-10 w-full rounded-sm border border-control bg-surface px-3 text-sm text-ink"
                />
              </div>
              <div className="sm:col-span-3">
                <select
                  aria-label={t.finance.periodFilterAll}
                  value={periodFilter}
                  onChange={(e) => { setPeriodFilter(e.target.value); setJournalPage(1); }}
                  className="min-h-10 w-full rounded-sm border border-control bg-surface px-3 text-sm text-ink"
                >
                  <option value="">{t.finance.periodFilterAll}</option>
                  {periodsData.items.map((p) => (
                    <option key={p.periodId} value={p.periodId}>
                      {p.periodCode}
                    </option>
                  ))}
                </select>
              </div>
              <div className="sm:col-span-3">
                <select
                  aria-label={t.finance.kindFilterAll}
                  value={kindFilter}
                  onChange={(e) => { setKindFilter(e.target.value); setJournalPage(1); }}
                  className="min-h-10 w-full rounded-sm border border-control bg-surface px-3 text-sm text-ink"
                >
                  <option value="">{t.finance.kindFilterAll}</option>
                  <option value="STANDARD">{t.finance.postedBadge}</option>
                  <option value="REVERSAL">{t.finance.reversalEntryBadge}</option>
                </select>
              </div>
            </div>

            {journalsError ? <p role="alert" className="p-4 text-sm text-danger">{journalsError}</p> : journalsData.items.length === 0 ? (
              <div className="px-4 py-8 text-center text-sm text-pebble">{t.finance.emptyJournals}</div>
            ) : (
              <div className="overflow-x-auto">
                <table className="block w-full border-collapse text-left text-[13px] md:table">
                  <thead className="hidden border-b border-hairline bg-canvas text-xs font-semibold text-pebble md:table-header-group">
                    <tr>
                      <th scope="col" className="px-3 py-2.5">{t.finance.colJournalNumber}</th>
                      <th scope="col" className="px-3 py-2.5">{t.finance.colDatePeriod}</th>
                      <th scope="col" className="px-3 py-2.5">{t.finance.colDescriptionSource}</th>
                      <th scope="col" className="px-3 py-2.5 text-right">{t.finance.colDebitCredit}</th>
                      <th scope="col" className="px-3 py-2.5 text-right">{t.finance.colStateAction}</th>
                    </tr>
                  </thead>
                  <tbody className="block md:table-row-group">
                    {journalsData.items.map((j) => {
                      const isSelected = selectedJournalId === j.journalId;
                      return (
                        <tr
                          key={j.journalId}
                          className={`block border-b border-hairline p-4 last:border-b-0 md:table-row md:p-0 ${
                            isSelected ? "bg-cobalt-wash" : ""
                          }`}
                        >
                          <td className="block pb-1.5 md:table-cell md:px-3 md:py-3 md:align-top">
                            <div className="font-code text-xs font-semibold whitespace-nowrap text-ink">
                              {j.journalNumber}
                            </div>
                            <div className="mt-1">
                              {j.entryKind === "REVERSAL" ? (
                                <span className="inline-flex items-center gap-1.5 rounded-full bg-warn-wash px-2.5 py-1 text-xs font-semibold text-warn">
                                  <RotateCcw className="h-3.5 w-3.5 shrink-0" strokeWidth={1.75} aria-hidden="true" />
                                  <span>{t.finance.reversalEntryBadge}</span>
                                </span>
                              ) : j.isReversed ? (
                                <span className="inline-flex items-center gap-1.5 rounded-full bg-danger-wash px-2.5 py-1 text-xs font-semibold text-danger">
                                  <RotateCcw className="h-3.5 w-3.5 shrink-0" strokeWidth={1.75} aria-hidden="true" />
                                  <span>{t.finance.reversedBadge}</span>
                                </span>
                              ) : (
                                <span className="inline-flex items-center gap-1.5 rounded-full bg-ok-wash px-2.5 py-1 text-xs font-semibold text-ok">
                                  <CheckCircle2 className="h-3.5 w-3.5 shrink-0" strokeWidth={1.75} aria-hidden="true" />
                                  <span>{t.finance.postedBadge}</span>
                                </span>
                              )}
                            </div>
                          </td>

                          <td className="block pb-1.5 md:table-cell md:px-3 md:py-3 md:align-top">
                            <span className="mr-1.5 text-xs font-medium text-pebble md:hidden">
                              {t.finance.colDatePeriod}:
                            </span>
                            <div className="font-code text-xs tabular-nums whitespace-nowrap text-ink">
                              {j.postingDate}
                            </div>
                            <div className="font-code text-xs whitespace-nowrap text-pebble">
                              {j.periodCode}
                            </div>
                          </td>

                          <td className="block min-w-0 pb-2 md:table-cell md:px-3 md:py-3 md:align-top">
                            <div className="text-xs font-medium break-words text-ink">{j.description}</div>
                            <div className="font-code mt-0.5 text-xs break-all text-pebble">
                              {sourceModuleLabel(j.sourceModule)} · {j.sourceEventKey}
                            </div>
                          </td>

                          <td className="block pb-2 md:table-cell md:px-3 md:py-3 md:text-right md:align-top">
                            <span className="mr-1.5 text-xs font-medium text-pebble md:hidden">
                              {t.finance.colDebitCredit}:
                            </span>
                            <div className="font-code text-xs font-semibold tabular-nums whitespace-nowrap text-ink">
                              {amount(j.totalDebit)}
                            </div>
                            <div className="text-xs text-pebble">
                              {Number(j.lineCount)} {t.finance.linesUnitLabel}
                            </div>
                          </td>

                          <td className="block md:table-cell md:px-3 md:py-3 md:text-right md:align-top">
                            <button
                              type="button"
                              aria-label={`${canPost && j.sourceModule === "GL_MANUAL" && j.entryKind === "STANDARD" && !j.isReversed ? t.finance.manageButton : t.finance.viewOnlyButton} (${j.journalNumber})`}
                              onClick={() => setSelectedJournalId(j.journalId)}
                              className="inline-flex min-h-9 items-center rounded-sm border border-hairline bg-surface px-2.5 text-xs font-semibold text-ink hover:bg-canvas"
                            >
                              {canPost && j.sourceModule === "GL_MANUAL" && j.entryKind === "STANDARD" && !j.isReversed ? t.finance.manageButton : t.finance.viewOnlyButton}
                            </button>
                          </td>
                        </tr>
                      );
                    })}
                  </tbody>
                </table>
              </div>
            )}
          </section>

          {journalBook && Number(journalsData.totalCount) > 40 &&
            <BookPaging locale={locale} page={journalPage} total={Number(journalsData.totalCount)} change={setJournalPage} />}

          {selectedJournal ? (
            <section className="overflow-hidden rounded-md border border-hairline bg-surface">
              <div className="flex flex-wrap items-start justify-between gap-2 border-b border-hairline bg-canvas px-4 py-2.5">
                <div>
                  <h2 className="text-xs font-semibold text-ink">
                    {t.finance.detailTitle} —{" "}
                    <span className="font-code whitespace-nowrap">{selectedJournal.journalNumber}</span>
                  </h2>
                  <p className="font-code mt-0.5 text-xs tabular-nums text-pebble">
                    {formatJakartaDateTime(selectedJournal.postedAtUtc, locale)}
                    {selectedJournal.auditNumber != null ? ` · ${t.finance.fiscalYears.auditNumberLabel} ${selectedJournal.auditNumber}` : ""}
                  </p>
                </div>
                <div className="space-y-1 text-right text-xs text-pebble">
                  <div>
                    <span>{t.finance.sourceTraceLabel}: </span>
                    <span className="font-code text-ink">
                      {sourceModuleLabel(selectedJournal.sourceModule)} / {selectedJournal.sourceEventKey}
                    </span>
                  </div>
                  <div>
                    <span>{t.finance.payloadHashLabel}: </span>
                    <span className="font-code text-ink" title={selectedJournal.payloadHash}>
                      {selectedJournal.payloadHash.slice(0, 16)}…
                    </span>
                  </div>
                </div>
              </div>

              <div className="space-y-4 p-4">
                {selectedJournal.reversalOfJournalId || selectedJournal.reversedByJournalId ? (
                  <div className="flex flex-wrap items-center gap-2 rounded-sm border border-hairline bg-canvas px-3 py-2 text-xs">
                    {selectedJournal.reversalOfJournalId ? (
                      <button
                        type="button"
                        onClick={() => setSelectedJournalId(selectedJournal.reversalOfJournalId!)}
                        className="inline-flex min-h-8 items-center gap-1.5 rounded-sm border border-hairline bg-surface px-2.5 text-xs font-semibold text-ink hover:bg-canvas"
                      >
                        <RotateCcw className="h-3.5 w-3.5" strokeWidth={1.75} aria-hidden="true" />
                        <span>{t.finance.viewOriginalJournalButton}</span>
                      </button>
                    ) : null}
                    {selectedJournal.reversedByJournalId ? (
                      <button
                        type="button"
                        onClick={() => setSelectedJournalId(selectedJournal.reversedByJournalId!)}
                        className="inline-flex min-h-8 items-center gap-1.5 rounded-sm border border-hairline bg-surface px-2.5 text-xs font-semibold text-ink hover:bg-canvas"
                      >
                        <RotateCcw className="h-3.5 w-3.5" strokeWidth={1.75} aria-hidden="true" />
                        <span>{t.finance.viewReversalJournalButton}</span>
                      </button>
                    ) : null}
                  </div>
                ) : null}

                <div className="overflow-x-auto rounded-sm border border-hairline">
                  <table className="w-full border-collapse text-left text-[13px]">
                    <thead className="hidden border-b border-hairline bg-canvas font-semibold text-xs text-pebble sm:table-header-group">
                      <tr>
                        <th scope="col" className="px-3 py-2">{t.finance.colLineAccount}</th>
                        <th scope="col" className="px-3 py-2">{t.finance.colLineMemo}</th>
                        <th scope="col" className="px-3 py-2 text-right">{t.finance.colLineDebit}</th>
                        <th scope="col" className="px-3 py-2 text-right">{t.finance.colLineCredit}</th>
                      </tr>
                    </thead>
                    <tbody>
                      {selectedJournal.lines.map((line) => (
                        <tr key={line.lineId} className="block border-b border-hairline p-3 last:border-b-0 sm:table-row sm:p-0">
                          <td className="block pb-1 sm:table-cell sm:px-3 sm:py-2">
                            <span className="font-code font-semibold whitespace-nowrap text-ink">
                              {line.accountCode}
                            </span>{" "}
                            <span className="text-pebble">{line.accountName}</span>
                          </td>
                          <td className="block pb-1 text-pebble sm:table-cell sm:px-3 sm:py-2">
                            {line.description ?? "—"}
                          </td>
                          <td className="block pb-0.5 sm:table-cell sm:px-3 sm:py-2 sm:text-right">
                            <span className="mr-1.5 font-medium text-pebble sm:hidden">
                              {t.finance.colLineDebit}:
                            </span>
                            <span className="font-code tabular-nums whitespace-nowrap text-ink">
                              {amount(line.debitAmount, true)}
                            </span>
                          </td>
                          <td className="block sm:table-cell sm:px-3 sm:py-2 sm:text-right">
                            <span className="mr-1.5 font-medium text-pebble sm:hidden">
                              {t.finance.colLineCredit}:
                            </span>
                            <span className="font-code tabular-nums whitespace-nowrap text-ink">
                              {amount(line.creditAmount, true)}
                            </span>
                          </td>
                        </tr>
                      ))}
                    </tbody>
                    <tfoot className="border-t border-hairline bg-canvas font-semibold">
                      <tr className="block p-3 sm:table-row sm:p-0">
                        <td colSpan={2} className="block pb-1 text-ink sm:table-cell sm:px-3 sm:py-2">
                          {t.finance.totalDebitLabel} / {t.finance.totalCreditLabel}
                        </td>
                        <td className="block pb-0.5 sm:table-cell sm:px-3 sm:py-2 sm:text-right">
                          <span className="mr-1.5 font-medium text-pebble sm:hidden">
                            {t.finance.totalDebitLabel}:
                          </span>
                          <span className="font-code tabular-nums whitespace-nowrap text-ink">
                            {amount(selectedJournal.totalDebit)}
                          </span>
                        </td>
                        <td className="block sm:table-cell sm:px-3 sm:py-2 sm:text-right">
                          <span className="mr-1.5 font-medium text-pebble sm:hidden">
                            {t.finance.totalCreditLabel}:
                          </span>
                          <span className="font-code tabular-nums whitespace-nowrap text-ink">
                            {amount(selectedJournal.totalCredit)}
                          </span>
                        </td>
                      </tr>
                    </tfoot>
                  </table>
                </div>

                {selectedJournal.sourceModule !== "GL_MANUAL" ? (
                  <p className="rounded-sm bg-canvas px-3 py-2.5 text-sm text-pebble">
                    {t.finance.journalRequests.subledgerReversalNotice}
                  </p>
                ) : null}

                {canPost && selectedJournal.sourceModule === "GL_MANUAL" && selectedJournal.entryKind === "STANDARD" && !selectedJournal.isReversed ? (
                  <form
                    onSubmit={handleReverseJournal}
                    noValidate
                    className="space-y-3 rounded-sm border border-hairline bg-canvas p-3.5"
                  >
                    <h3 className="flex items-center gap-1.5 text-xs font-semibold text-ink">
                      <RotateCcw className="h-3.5 w-3.5 text-danger" strokeWidth={1.75} aria-hidden="true" />
                      <span>{t.finance.journalRequests.requestReversalTitle}</span>
                    </h3>
                    <div className="grid grid-cols-1 gap-3 sm:grid-cols-12">
                      <div className="sm:col-span-3">
                        <label htmlFor="reversal-date" className="block text-xs font-semibold text-pebble">
                          {t.finance.reverseDateLabel}
                        </label>
                        <input
                          id="reversal-date"
                          type="date"
                          value={reversalDate}
                          onChange={(e) => {
                            setReversalDate(e.target.value);
                            if (reversalError) setReversalError(null);
                          }}
                          aria-invalid={reversalError?.field === "date"}
                          aria-describedby={reversalError?.field === "date" ? "reversal-error" : undefined}
                          className={`font-code mt-1 h-9 w-full rounded-sm border bg-surface px-2.5 text-sm tabular-nums text-ink ${
                            reversalError?.field === "date" ? "border-danger" : "border-control"
                          }`}
                        />
                      </div>
                      <div className="sm:col-span-6">
                        <label htmlFor="reversal-reason" className="block text-xs font-semibold text-pebble">
                          {t.finance.reverseReasonLabel}
                        </label>
                        <input
                          id="reversal-reason"
                          type="text"
                          value={reversalReason}
                          onChange={(e) => {
                            setReversalReason(e.target.value);
                            if (reversalError) setReversalError(null);
                          }}
                          placeholder={t.finance.reverseReasonPlaceholder}
                          aria-invalid={reversalError?.field === "reason"}
                          aria-describedby={reversalError?.field === "reason" ? "reversal-error" : undefined}
                          className={`mt-1 h-9 w-full rounded-sm border bg-surface px-2.5 text-sm text-ink ${
                            reversalError?.field === "reason" ? "border-danger" : "border-control"
                          }`}
                        />
                      </div>
                      <div className="flex items-end sm:col-span-3">
                        <button
                          type="submit"
                          disabled={reversalBusy}
                          className="inline-flex min-h-9 w-full items-center justify-center rounded-sm border border-hairline bg-surface px-3 text-xs font-semibold text-danger hover:bg-danger-wash disabled:opacity-60"
                        >
                          {reversalBusy ? t.finance.journalRequests.requestReversalBusy : t.finance.journalRequests.requestReversalButton}
                        </button>
                      </div>
                    </div>
                    {reversalRequestNotice ? (
                      <p role="status" className="rounded-sm bg-ok-wash px-3 py-2.5 text-xs font-medium text-ok">
                        {t.finance.journalRequests.reversalRequestNotice}
                      </p>
                    ) : null}
                    {reversalError ? (
                      <p id="reversal-error" role="alert" className="text-xs font-medium text-danger">
                        {reversalError.message}
                      </p>
                    ) : null}
                  </form>
                ) : null}
              </div>
            </section>
          ) : null}
          <RecurringAllocationsPanel
            tenantId={tenantId}
            entityId={entityId}
            defaultPeriodId={periodsData.items.find((p) => p.status === "OPEN")?.periodId}
          />
        </div>
      ) : null}

      {activeTab === "coa" ? (
        <div id="panel-coa" role="tabpanel" aria-labelledby="tab-btn-coa" className="space-y-6">
          {canManageConfig ? (
            <section className="overflow-hidden rounded-md border border-hairline bg-surface">
              <div className="border-b border-hairline bg-canvas px-4 py-2.5">
                <h2 className="text-xs font-semibold text-ink">{t.finance.addAccountTitle}</h2>
              </div>
              <form onSubmit={handleCreateAccount} noValidate className="grid grid-cols-1 gap-4 p-4 sm:grid-cols-12">
                <div className="sm:col-span-3">
                  <label htmlFor="new-acc-code" className="block text-xs font-semibold text-pebble">
                    {t.finance.accountCodeLabel}
                  </label>
                  <input
                    id="new-acc-code"
                    type="text"
                    value={newAccCode}
                    onChange={(e) => {
                      setNewAccCode(e.target.value);
                      if (accountError) setAccountError(null);
                    }}
                    placeholder="5310"
                    aria-invalid={accountError?.field === "code"}
                    aria-describedby={accountError?.field === "code" ? "account-create-error" : undefined}
                    className={`font-code mt-1.5 h-10 w-full rounded-sm border bg-surface px-3 text-sm text-ink ${
                      accountError?.field === "code" ? "border-danger" : "border-control"
                    }`}
                  />
                </div>
                <div className="sm:col-span-5">
                  <label htmlFor="new-acc-name" className="block text-xs font-semibold text-pebble">
                    {t.finance.accountNameLabel}
                  </label>
                  <input
                    id="new-acc-name"
                    type="text"
                    value={newAccName}
                    onChange={(e) => {
                      setNewAccName(e.target.value);
                      if (accountError) setAccountError(null);
                    }}
                    placeholder="Beban Sewa Gudang"
                    aria-invalid={accountError?.field === "name"}
                    aria-describedby={accountError?.field === "name" ? "account-create-error" : undefined}
                    className={`mt-1.5 h-10 w-full rounded-sm border bg-surface px-3 text-sm text-ink ${
                      accountError?.field === "name" ? "border-danger" : "border-control"
                    }`}
                  />
                </div>
                <div className="sm:col-span-4">
                  <label htmlFor="new-acc-type" className="block text-xs font-semibold text-pebble">
                    {t.finance.accountTypeLabel}
                  </label>
                  <select
                    id="new-acc-type"
                    value={newAccType}
                    onChange={(e) => setNewAccType(e.target.value)}
                    className="mt-1.5 min-h-10 w-full rounded-sm border border-control bg-surface px-3 text-sm text-ink"
                  >
                    {["ASSET", "LIABILITY", "EQUITY", "REVENUE", "EXPENSE"].map((typ) => (
                      <option key={typ} value={typ}>
                        {t.finance.accountTypeLabels[typ] ?? typ}
                      </option>
                    ))}
                  </select>
                </div>

                <div className="sm:col-span-4">
                  <label htmlFor="new-acc-category" className="block text-xs font-semibold text-pebble">
                    {t.finance.accountCategoryLabel}
                  </label>
                  <select
                    id="new-acc-category"
                    value={newAccCategory}
                    onChange={(e) => setNewAccCategory(e.target.value)}
                    className="mt-1.5 min-h-10 w-full rounded-sm border border-control bg-surface px-3 text-sm text-ink"
                  >
                    {ACCOUNT_CATEGORIES.map((cat) => (
                      <option key={cat} value={cat}>
                        {cat === "FIXED_ASSET_CONTROL" ? (locale === "id-ID" ? "Akun kontrol aset tetap" : "Fixed asset control")
                          : cat === "FIXED_ASSET_CONTRA" ? (locale === "id-ID" ? "Akun kontra aset tetap" : "Fixed asset contra")
                          : t.finance.accountCategoryLabels[cat] ?? cat}
                      </option>
                    ))}
                  </select>
                </div>

                <div className="sm:col-span-4">
                  <label htmlFor="new-acc-parent" className="block text-xs font-semibold text-pebble">
                    {t.finance.parentAccountLabel}
                  </label>
                  <select
                    id="new-acc-parent"
                    value={newAccParentId}
                    onChange={(e) => setNewAccParentId(e.target.value)}
                    className="mt-1.5 min-h-10 w-full rounded-sm border border-control bg-surface px-3 text-sm text-ink"
                  >
                    <option value="">{t.finance.noParentOption}</option>
                    {headerAccounts.map((h) => (
                      <option key={h.accountId} value={h.accountId}>
                        {h.accountCode} — {h.name}
                      </option>
                    ))}
                  </select>
                </div>

                <div className="flex flex-col justify-end gap-1 sm:col-span-4">
                  <label className="flex cursor-pointer items-center gap-2 text-xs text-ink">
                    <input
                      type="checkbox"
                      checked={newAccCategory !== "HEADER_GROUP" && newAccAllowPosting}
                      disabled={newAccCategory === "HEADER_GROUP"}
                      onChange={(e) => setNewAccAllowPosting(e.target.checked)}
                      className="h-4 w-4 rounded-xs accent-ink"
                    />
                    <span>{t.finance.allowPostingCheck}</span>
                  </label>
                  <label className="flex cursor-pointer items-center gap-2 text-xs text-ink">
                    <input
                      type="checkbox"
                      checked={newAccControl}
                      onChange={(e) => setNewAccControl(e.target.checked)}
                      className="h-4 w-4 rounded-xs accent-ink"
                    />
                    <span>{t.finance.controlAccountCheck}</span>
                  </label>
                </div>

                {accountError ? (
                  <p id="account-create-error" role="alert" className="text-xs font-medium text-danger sm:col-span-12">
                    {accountError.message}
                  </p>
                ) : null}

                <div className="sm:col-span-12">
                  <button
                    type="submit"
                    disabled={accountBusy}
                    className="inline-flex min-h-10 items-center rounded-sm bg-ink px-4 text-sm font-semibold text-canvas hover:bg-inkline disabled:opacity-60"
                  >
                    {accountBusy ? t.finance.createAccountBusy : t.finance.createAccountButton}
                  </button>
                </div>
              </form>
            </section>
          ) : null}

          <section className="overflow-hidden rounded-md border border-hairline bg-surface">
            <div className="flex items-center justify-between border-b border-hairline bg-canvas px-4 py-2.5">
              <h2 className="text-xs font-semibold text-ink">{t.finance.coaTitle}</h2>
              <span className="font-code text-xs tabular-nums text-pebble">
                {Number(accountsData.items.length)}
              </span>
            </div>
            {accountTableError ? (
              <p id="account-table-error" role="alert" className="border-b border-hairline bg-danger-wash px-4 py-2.5 text-xs text-danger">
                {accountTableError}
              </p>
            ) : null}
            <div className="overflow-x-auto">
              <table className="w-full border-collapse text-left text-[13px]">
                <thead className="hidden border-b border-hairline bg-canvas font-semibold text-xs text-pebble md:table-header-group">
                  <tr>
                    <th scope="col" className="px-4 py-2.5">{t.finance.accountCodeLabel} &amp; {t.finance.accountNameLabel}</th>
                    <th scope="col" className="px-4 py-2.5">{t.finance.accountTypeLabel}</th>
                    <th scope="col" className="px-4 py-2.5">{t.finance.accountCategoryLabel}</th>
                    <th scope="col" className="px-4 py-2.5 text-right">Status</th>
                  </tr>
                </thead>
                <tbody>
                  {accountsData.items.map((acc) => {
                    const isHeader = acc.accountCategory === "HEADER_GROUP";
                    return (
                      <tr
                        key={acc.accountId}
                        className={`block border-b border-hairline p-3 last:border-b-0 md:table-row md:p-0 ${
                          isHeader ? "bg-canvas font-semibold" : ""
                        }`}
                      >
                        <td className="block pb-1 md:table-cell md:px-4 md:py-2.5">
                          <span className={`font-code inline-flex items-center whitespace-nowrap text-ink ${acc.parentAccountId ? "md:pl-4" : ""}`}>
                            {acc.parentAccountId ? (
                              <CornerDownRight className="mr-1 h-3.5 w-3.5 shrink-0 text-pebble" strokeWidth={1.75} aria-hidden="true" />
                            ) : null}
                            {acc.accountCode}
                          </span>{" "}
                          <span className="text-ink">{acc.name}</span>
                        </td>
                        <td className="block pb-1 text-pebble md:table-cell md:px-4 md:py-2.5">
                          {t.finance.accountTypeLabels[acc.accountType] ?? acc.accountType} ·{" "}
                          {t.finance.normalBalanceLabels[acc.normalBalance] ?? acc.normalBalance}
                        </td>
                        <td className="block pb-1.5 md:table-cell md:px-4 md:py-2.5">
                          <div className="flex flex-wrap gap-1.5">
                            <span className="rounded-sm border border-hairline bg-surface px-2 py-0.5 text-xs text-pebble">
                              {isHeader ? t.finance.headerGroupTag : t.finance.postableTag}
                            </span>
                            {acc.isControlAccount ? (
                              <span className="rounded-sm bg-warn-wash px-2 py-0.5 text-xs font-semibold text-warn">
                                {t.finance.controlTag}
                              </span>
                            ) : null}
                          </div>
                        </td>
                        <td className="block md:table-cell md:px-4 md:py-2.5 md:text-right">
                          <div className="flex flex-wrap items-center gap-2 md:justify-end">
                            <span
                              className={`inline-flex items-center gap-1.5 rounded-full px-2.5 py-1 text-xs font-semibold ${
                                acc.status === "ACTIVE"
                                  ? "bg-ok-wash text-ok"
                                  : "bg-danger-wash text-danger"
                              }`}
                            >
                              {acc.status === "ACTIVE" ? (
                                <CheckCircle2 className="h-3.5 w-3.5 shrink-0" strokeWidth={1.75} aria-hidden="true" />
                              ) : (
                                <AlertCircle className="h-3.5 w-3.5 shrink-0" strokeWidth={1.75} aria-hidden="true" />
                              )}
                              <span>{acc.status === "ACTIVE" ? t.partners.statusLabels.ACTIVE : t.partners.statusLabels.INACTIVE}</span>
                            </span>
                            {canManageConfig ? (
                              <button
                                type="button"
                                disabled={accountToggleBusyId === acc.accountId}
                                onClick={() => handleToggleAccountStatus(acc)}
                                className="inline-flex min-h-8 items-center rounded-sm border border-hairline bg-surface px-2.5 text-xs font-semibold text-ink hover:bg-canvas disabled:opacity-60"
                              >
                                {acc.status === "ACTIVE" ? t.finance.deactivateAccountButton : t.finance.activateAccountButton}
                              </button>
                            ) : null}
                          </div>
                        </td>
                      </tr>
                    );
                  })}
                </tbody>
              </table>
            </div>
          </section>

          <section className="overflow-hidden rounded-md border border-hairline bg-surface">
            <div className="border-b border-hairline bg-canvas px-4 py-2.5">
              <h2 className="text-xs font-semibold text-ink">{t.finance.mappingsTitle}</h2>
            </div>
            {mappingError ? (
              <p role="alert" className="border-b border-hairline bg-danger-wash px-4 py-2.5 text-xs text-danger">
                {mappingError}
              </p>
            ) : null}
            <div className="overflow-x-auto">
              <table className="w-full border-collapse text-left text-[13px]">
                <thead className="hidden border-b border-hairline bg-canvas font-semibold text-xs text-pebble md:table-header-group">
                  <tr>
                    <th scope="col" className="px-4 py-2.5">{t.finance.colPurpose}</th>
                    <th scope="col" className="px-4 py-2.5">{t.finance.colMappedAccount}</th>
                    {canManageConfig ? <th scope="col" className="px-4 py-2.5 text-right">{t.finance.colMappingAction}</th> : null}
                  </tr>
                </thead>
                <tbody>
                  {mappingsData.requiredPurposes.map((purpose) => {
                    const current = mappingsData.items.find((m) => m.purposeCode === purpose);
                    const draftAccountId = mappingDrafts[purpose] ?? current?.accountId ?? "";
                    const isDirty = Boolean(draftAccountId && draftAccountId !== (current?.accountId ?? ""));
                    return (
                      <tr key={purpose} className="block border-b border-hairline p-3 last:border-b-0 md:table-row md:p-0">
                        <td className="block pb-1.5 md:table-cell md:px-4 md:py-2.5">
                          <div className="font-semibold text-ink">
                            {t.finance.mappingPurposeLabels[purpose] ?? purpose}
                          </div>
                          <div className="font-code text-xs text-pebble">{purpose}</div>
                        </td>
                        <td className="block pb-2 md:table-cell md:px-4 md:py-2.5">
                          {canManageConfig ? (
                            <select
                              aria-label={t.finance.mappingPurposeLabels[purpose] ?? purpose}
                              value={draftAccountId}
                              onChange={(e) => {
                                const val = e.target.value;
                                setMappingDrafts((prev) => ({ ...prev, [purpose]: val }));
                                if (mappingError) setMappingError(null);
                              }}
                              className="min-h-10 w-full rounded-sm border border-control bg-surface px-3 text-sm text-ink"
                            >
                              {postableAccounts.map((acc) => (
                                <option key={acc.accountId} value={acc.accountId}>
                                  {acc.accountCode} — {acc.name} ({t.finance.accountTypeLabels[acc.accountType] ?? acc.accountType})
                                </option>
                              ))}
                            </select>
                          ) : current ? (
                            <span className="font-code whitespace-nowrap text-ink">
                              {current.accountCode} — {current.accountName}
                            </span>
                          ) : (
                            <span>—</span>
                          )}
                        </td>
                        {canManageConfig ? (
                          <td className="block md:table-cell md:px-4 md:py-2.5 md:text-right">
                            <button
                              type="button"
                              disabled={mappingBusyPurpose === purpose}
                              onClick={() => handleSaveMapping(purpose)}
                              className={`inline-flex min-h-9 items-center rounded-sm px-3 text-xs font-semibold disabled:opacity-60 ${
                                isDirty
                                  ? "bg-ink text-canvas hover:bg-inkline"
                                  : "border border-hairline bg-surface text-ink hover:bg-canvas"
                              }`}
                            >
                              {t.finance.saveMappingButton}
                            </button>
                          </td>
                        ) : null}
                      </tr>
                    );
                  })}
                </tbody>
              </table>
            </div>
          </section>
          <DimensionsPanel tenantId={tenantId} entityId={entityId} />
          <CurrencyRatesPanel tenantId={tenantId} entityId={entityId} />
        </div>
      ) : null}

      {activeTab === "tax" ? (
        <div id="panel-tax" role="tabpanel" aria-labelledby="tab-btn-tax" className="space-y-6">
          <TaxPeriodsPanel key={entityId} tenantId={tenantId} entityId={entityId} actor={user.userId}
            permissions={detail.effectivePermissions} />
          {detail.effectivePermissions.includes("finance.read") && <TaxRegistersPanel key={entityId} tenantId={tenantId} entityId={entityId} />}
          <section id="fiscal-years" className="overflow-hidden rounded-md border border-hairline bg-surface">
            <div className="border-b border-hairline bg-canvas px-4 py-2.5">
              <h2 className="text-xs font-semibold text-ink">{t.finance.fiscalYears.title}</h2>
              <p className="mt-0.5 text-xs leading-relaxed text-pebble">{t.finance.fiscalYears.intro}</p>
            </div>

            {canManageConfig ? (
              <form onSubmit={handleCreateFiscalYear} noValidate className="flex flex-wrap items-end gap-3 border-b border-hairline p-4">
                <div>
                  <label htmlFor="new-fiscal-year" className="block text-xs font-semibold text-pebble">
                    {t.finance.fiscalYears.createLabel}
                  </label>
                  <input
                    id="new-fiscal-year"
                    type="number"
                    min="2000"
                    max="2100"
                    value={newFiscalYear}
                    onChange={(e) => {
                      setNewFiscalYear(e.target.value);
                      if (fiscalYearError) setFiscalYearError(null);
                    }}
                    className="font-code mt-1 h-9 w-28 rounded-sm border border-control bg-surface px-2.5 text-sm tabular-nums text-ink"
                  />
                </div>
                <button
                  type="submit"
                  disabled={fiscalYearBusy !== null}
                  className="inline-flex min-h-9 items-center justify-center rounded-sm bg-ink px-3 text-xs font-semibold text-canvas hover:bg-inkline disabled:opacity-60"
                >
                  {fiscalYearBusy === "create" ? t.finance.fiscalYears.createBusy : t.finance.fiscalYears.createButton}
                </button>
              </form>
            ) : null}

            {fiscalYearError ? (
              <p role="alert" className="border-b border-hairline px-4 py-2 text-xs font-medium text-danger">
                {fiscalYearError}
              </p>
            ) : null}
            {fiscalYearNotice ? (
              <p role="status" className="border-b border-hairline px-4 py-2 text-xs font-medium text-ok">
                {fiscalYearNotice}
              </p>
            ) : null}

            {!fiscalYearsData || fiscalYearsData.items.length === 0 ? (
              <p className="p-4 text-sm text-pebble">{t.finance.fiscalYears.empty}</p>
            ) : (
              <div className="overflow-x-auto">
                <table className="w-full border-collapse text-left text-[13px]">
                  <thead className="hidden border-b border-hairline bg-canvas text-xs font-semibold text-pebble md:table-header-group">
                    <tr>
                      <th scope="col" className="px-4 py-2.5">{t.finance.fiscalYears.colYear}</th>
                      <th scope="col" className="px-4 py-2.5">{t.finance.fiscalYears.colStatus}</th>
                      <th scope="col" className="px-4 py-2.5">{t.finance.fiscalYears.colPeriods}</th>
                      <th scope="col" className="px-4 py-2.5">{t.finance.fiscalYears.colAdjustment}</th>
                      <th scope="col" className="px-4 py-2.5">{t.finance.fiscalYears.colClosing}</th>
                      <th scope="col" className="px-4 py-2.5 text-right">{t.finance.fiscalYears.colAction}</th>
                    </tr>
                  </thead>
                  <tbody>
                    {fiscalYearsData.items.map((y) => {
                      const year = Number(y.fiscalYear);
                      const selected = selectedFiscalYear === year;
                      return (
                        <tr
                          key={year}
                          aria-selected={selected}
                          className={`block border-b border-hairline p-3 last:border-b-0 md:table-row md:p-0 ${selected ? "bg-cobalt-wash" : ""}`}
                        >
                          <td className="block pb-1 md:table-cell md:px-4 md:py-2.5">
                            <span className="font-code font-semibold text-ink">{year}</span>
                          </td>
                          <td className="block pb-1 md:table-cell md:px-4 md:py-2.5">
                            <PeriodStatusBadge
                              status={y.status}
                              label={y.status === "CLOSED" ? t.finance.fiscalYears.statusClosed : t.finance.fiscalYears.statusOpen}
                            />
                          </td>
                          <td className="block pb-1 md:table-cell md:px-4 md:py-2.5">
                            <span className="mr-1.5 font-medium text-pebble md:hidden">{t.finance.fiscalYears.colPeriods}:</span>
                            <span className="font-code tabular-nums text-ink">{Number(y.closedPeriodCount)} / 12</span>
                          </td>
                          <td className="block pb-1 md:table-cell md:px-4 md:py-2.5">
                            <span className="mr-1.5 font-medium text-pebble md:hidden">{t.finance.fiscalYears.colAdjustment}:</span>
                            <span className="text-ink">
                              {y.adjustmentPeriodStatus
                                ? (t.finance.periodStatusLabels[y.adjustmentPeriodStatus] ?? y.adjustmentPeriodStatus)
                                : t.finance.fiscalYears.adjustmentMissing}
                            </span>
                          </td>
                          <td className="block pb-1 md:table-cell md:px-4 md:py-2.5">
                            <span className="mr-1.5 font-medium text-pebble md:hidden">{t.finance.fiscalYears.colClosing}:</span>
                            <span className="font-code text-ink">{y.closingJournalNumber ?? "—"}</span>
                          </td>
                          <td className="block md:table-cell md:px-4 md:py-2.5 md:text-right">
                            <button
                              type="button"
                              onClick={() => {
                                setSelectedFiscalYear(year);
                                setFiscalYearError(null);
                              }}
                              className="inline-flex min-h-8 items-center rounded-sm border border-hairline bg-surface px-2.5 text-xs font-semibold text-ink hover:bg-canvas"
                            >
                              {t.finance.fiscalYears.colAction} {year}
                            </button>
                          </td>
                        </tr>
                      );
                    })}
                  </tbody>
                </table>
              </div>
            )}

            {(() => {
              const y: FiscalYearDto | undefined = fiscalYearsData?.items.find((x) => Number(x.fiscalYear) === selectedFiscalYear);
              if (!y) return null;
              const year = Number(y.fiscalYear);
              const closed = y.status === "CLOSED";
              return (
                <div id="fiscal-year-detail" className="space-y-3 border-t border-hairline p-4">
                  <h3 className="text-xs font-semibold text-ink">
                    {t.finance.fiscalYears.title} {year} ·{" "}
                    {closed ? t.finance.fiscalYears.statusClosed : t.finance.fiscalYears.statusOpen}
                  </h3>
                  {closed && y.closedByDisplayName && y.closedAtUtc ? (
                    <p className="text-xs text-pebble">
                      {t.finance.fiscalYears.closedBy} {y.closedByDisplayName} · {formatJakartaDateTime(y.closedAtUtc, locale)}
                    </p>
                  ) : null}
                  {!closed && y.reopenReason ? (
                    <p className="text-xs text-pebble">
                      {t.finance.fiscalYears.reopenedReason}: {y.reopenReason}
                    </p>
                  ) : null}
                  {!closed ? (
                    y.blockers.length > 0 ? (
                      <div className="rounded-sm border border-warn bg-warn-wash p-3">
                        <p className="text-xs font-semibold text-warn">{t.finance.fiscalYears.blockersLabel}</p>
                        <ul className="mt-1 list-disc space-y-0.5 pl-5 text-xs text-ink">
                          {y.blockers.map((b) => (
                            <li key={b}>{t.finance.fiscalYears[`blocker_${b}`] ?? b}</li>
                          ))}
                        </ul>
                      </div>
                    ) : (
                      <p className="flex items-center gap-1.5 text-xs font-semibold text-ok">
                        <CheckCircle2 className="h-3.5 w-3.5" strokeWidth={1.75} aria-hidden="true" />
                        {t.finance.fiscalYears.readyToClose}
                      </p>
                    )
                  ) : null}

                  {!closed && (canPost || canManageConfig) ? (
                    <div className="flex flex-wrap items-end gap-3">
                      <div className="min-w-[240px] flex-1">
                        <label htmlFor="fiscal-year-note" className="block text-xs font-semibold text-pebble">
                          {t.finance.fiscalYears.closeNoteLabel}
                        </label>
                        <input
                          id="fiscal-year-note"
                          type="text"
                          value={fiscalYearNote}
                          onChange={(e) => setFiscalYearNote(e.target.value)}
                          className="mt-1 min-h-9 w-full max-w-md rounded-sm border border-control bg-surface px-3 text-sm text-ink"
                        />
                      </div>
                      <button
                        type="button"
                        disabled={fiscalYearBusy !== null || y.blockers.length > 0}
                        onClick={() => handleCloseFiscalYear(year)}
                        aria-describedby="fiscal-year-close-hint"
                        className="inline-flex min-h-9 items-center rounded-sm bg-ink px-3 text-xs font-semibold text-canvas hover:bg-inkline disabled:opacity-60"
                      >
                        {fiscalYearBusy === "close" ? t.finance.fiscalYears.closeBusy : t.finance.fiscalYears.closeButton}
                      </button>
                      <p id="fiscal-year-close-hint" className="w-full text-xs leading-relaxed text-pebble">
                        {t.finance.fiscalYears.closeHint}
                      </p>
                    </div>
                  ) : null}

                  {closed && canManageConfig ? (
                    <div className="flex flex-wrap items-end gap-3">
                      <div className="min-w-[240px] flex-1">
                        <label htmlFor="fiscal-year-reopen-reason" className="block text-xs font-semibold text-pebble">
                          {t.finance.fiscalYears.reopenReasonLabel}
                        </label>
                        <input
                          id="fiscal-year-reopen-reason"
                          type="text"
                          value={fiscalYearReopenReason}
                          onChange={(e) => setFiscalYearReopenReason(e.target.value)}
                          className="mt-1 min-h-9 w-full max-w-md rounded-sm border border-control bg-surface px-3 text-sm text-ink"
                        />
                      </div>
                      <button
                        type="button"
                        disabled={fiscalYearBusy !== null}
                        onClick={() => handleReopenFiscalYear(year)}
                        className="inline-flex min-h-9 items-center rounded-sm border border-hairline bg-surface px-3 text-xs font-semibold text-danger hover:bg-danger-wash disabled:opacity-60"
                      >
                        {fiscalYearBusy === "reopen" ? t.finance.fiscalYears.reopenBusy : t.finance.fiscalYears.reopenButton}
                      </button>
                    </div>
                  ) : null}
                </div>
              );
            })()}
          </section>

          <section className="overflow-hidden rounded-md border border-hairline bg-surface">
            <div className="border-b border-hairline bg-canvas px-4 py-2.5">
              <h2 className="text-xs font-semibold text-ink">{t.finance.periodsTitle}</h2>
            </div>

            {canManageConfig ? (
              <div className="space-y-4 border-b border-hairline p-4">

                <div id="period-close-strip" className="space-y-2">
                  <div className="flex flex-wrap items-end gap-3">
                    <div className="min-w-[240px] flex-1">
                      <label htmlFor="period-close-note" className="block text-xs font-semibold text-pebble">
                        {t.finance.periodCloseStripTitle} — {t.finance.closePeriodNoteLabel}
                      </label>
                      <input
                        id="period-close-note"
                        type="text"
                        value={closeNote}
                        onChange={(e) => setCloseNote(e.target.value)}
                        placeholder={t.finance.closePeriodNotePlaceholder}
                        className="mt-1 min-h-10 w-full max-w-md rounded-sm border border-control bg-surface px-3 text-sm text-ink"
                      />
                    </div>
                  </div>
                  {periodCloseError ? (
                    <p role="alert" className="text-xs font-medium text-danger">
                      {periodCloseError}
                    </p>
                  ) : null}
                </div>
              </div>
            ) : null}

            <div className="overflow-x-auto">
              <table className="w-full border-collapse text-left text-[13px]">
                <thead className="hidden border-b border-hairline bg-canvas font-semibold text-xs text-pebble md:table-header-group">
                  <tr>
                    <th scope="col" className="px-4 py-2.5">{t.finance.periodCodeLabel}</th>
                    <th scope="col" className="px-4 py-2.5">{t.finance.startDateLabel} – {t.finance.endDateLabel}</th>
                    <th scope="col" className="px-4 py-2.5">Status</th>
                    {canManageConfig ? <th scope="col" className="px-4 py-2.5 text-right">{t.finance.colMappingAction}</th> : null}
                  </tr>
                </thead>
                <tbody>
                  {periodsData.items.map((p) => (
                    <tr key={p.periodId} className="block border-b border-hairline p-3 last:border-b-0 md:table-row md:p-0">
                      <td className="block pb-1 md:table-cell md:px-4 md:py-2.5">
                        <span className="mr-1.5 font-medium text-pebble md:hidden">
                          {t.finance.periodCodeLabel}:
                        </span>
                        <span className="font-code font-semibold whitespace-nowrap text-ink">
                          {p.periodCode}
                        </span>
                        {Number(p.periodNumber) === 13 ? (
                          <span className="ml-2 rounded-full border border-hairline px-2 py-0.5 text-xs text-pebble">
                            {t.finance.fiscalYears.adjustmentTag}
                          </span>
                        ) : null}
                      </td>
                      <td className="block pb-1 md:table-cell md:px-4 md:py-2.5">
                        <span className="mr-1.5 font-medium text-pebble md:hidden">
                          {t.finance.dateRangeMobileLabel}:
                        </span>
                        <span className="font-code tabular-nums whitespace-nowrap text-pebble">
                          {p.startDate} .. {p.endDate}
                        </span>
                      </td>
                      <td className="block pb-1.5 md:table-cell md:px-4 md:py-2.5">
                        <span className="mr-1.5 font-medium text-pebble md:hidden">Status:</span>
                        <PeriodStatusBadge status={p.status} label={t.finance.periodStatusLabels[p.status] ?? p.status} />
                      </td>
                      {canManageConfig ? (
                        <td className="block md:table-cell md:px-4 md:py-2.5 md:text-right">
                          {p.status === "OPEN" ? (
                            <div className="flex flex-wrap items-center gap-2 md:justify-end">
                              <span className="text-xs text-pebble">{t.finance.fiscalYears.softLocksLabel}:</span>
                              {(
                                [
                                  ["arLocked", t.finance.fiscalYears.lockAr],
                                  ["apLocked", t.finance.fiscalYears.lockAp],
                                  ["allLocked", t.finance.fiscalYears.lockAll],
                                ] as const
                              ).map(([key, label]) => (
                                <label key={key} className="inline-flex min-h-8 items-center gap-1.5 text-xs text-ink">
                                  <input
                                    type="checkbox"
                                    checked={p[key]}
                                    disabled={closeBusyId === p.periodId}
                                    onChange={() => void handleSoftLock(p, key)}
                                    className="h-4 w-4 accent-ink"
                                  />
                                  {label}
                                </label>
                              ))}
                              <button
                                type="button"
                                disabled={closeBusyId === p.periodId}
                                onClick={() => handleClosePeriod(p.periodId, false)}
                                className="inline-flex min-h-8 items-center rounded-sm border border-hairline bg-surface px-2.5 text-xs font-semibold text-warn hover:bg-warn-wash disabled:opacity-60"
                              >
                                {t.finance.closePeriodButton}
                              </button>
                            </div>
                          ) : p.status === "CLOSED" ? (
                            <button
                              type="button"
                              disabled={closeBusyId === p.periodId}
                              onClick={() => handleClosePeriod(p.periodId, true)}
                              className="inline-flex min-h-8 items-center rounded-sm border border-hairline bg-surface px-2.5 text-xs font-semibold text-danger hover:bg-danger-wash disabled:opacity-60"
                            >
                              {t.finance.fiscalYears.lockPermanent}
                            </button>
                          ) : (
                            <span className="text-xs text-pebble">—</span>
                          )}
                        </td>
                      ) : null}
                    </tr>
                  ))}
                </tbody>
              </table>
            </div>
          </section>

          <section className="overflow-hidden rounded-md border border-hairline bg-surface">
            <div className="flex flex-wrap items-center justify-between gap-2 border-b border-hairline bg-canvas px-4 py-2.5">
              <div className="flex items-center gap-2">
                <Receipt className="h-4 w-4 text-pebble" strokeWidth={1.75} aria-hidden="true" />
                <h2 className="text-xs font-semibold text-ink">{t.finance.taxCodesTitle}</h2>
              </div>
              <span className="font-code text-xs tabular-nums text-pebble">
                {Number(taxData.items.length)}
              </span>
            </div>

            <div className="grid grid-cols-1 divide-y divide-hairline lg:grid-cols-2 lg:divide-x lg:divide-y-0">
              <div className="space-y-4 p-4">
                <h3 className="text-xs font-semibold text-ink">{t.finance.taxPreviewTitle}</h3>
                <form onSubmit={handleEvaluateTaxPreview} noValidate className="space-y-3">
                  <div>
                    <label htmlFor="tax-preview-code" className="block text-xs font-semibold text-pebble">
                      {t.finance.taxPreviewCodeLabel}
                    </label>
                    <select
                      id="tax-preview-code"
                      value={previewTaxCodeId}
                      onChange={(e) => {
                        setPreviewTaxCodeId(e.target.value);
                        if (previewError) setPreviewError(null);
                      }}
                      aria-invalid={previewError?.field === "code"}
                      aria-describedby={previewError?.field === "code" ? "tax-preview-error" : undefined}
                      className={`mt-1 h-9 w-full rounded-sm border bg-surface px-2.5 text-xs text-ink ${
                        previewError?.field === "code" ? "border-danger" : "border-control"
                      }`}
                    >
                      <option value="">{t.finance.selectTaxCodeOption}</option>
                      {taxData.items.filter((tc) => tc.status === "ACTIVE").map((tc) => (
                        <option key={tc.taxCodeId} value={tc.taxCodeId}>
                          {tc.code} — {tc.name}
                        </option>
                      ))}
                    </select>
                  </div>

                  <div className="grid grid-cols-1 gap-3 sm:grid-cols-2">
                    <div>
                      <label htmlFor="tax-preview-amount" className="block text-xs font-semibold text-pebble">
                        {t.finance.taxPreviewAmountLabel}
                      </label>
                      <input
                        id="tax-preview-amount"
                        type="number"
                        min="1"
                        step="1"
                        value={previewGrossAmount}
                        onChange={(e) => {
                          setPreviewGrossAmount(e.target.value);
                          if (previewError) setPreviewError(null);
                        }}
                        aria-invalid={previewError?.field === "amount"}
                        aria-describedby={previewError?.field === "amount" ? "tax-preview-error" : undefined}
                        className={`font-code mt-1 h-9 w-full rounded-sm border bg-surface px-2.5 text-right text-sm tabular-nums text-ink ${
                          previewError?.field === "amount" ? "border-danger" : "border-control"
                        }`}
                      />
                    </div>
                    <div>
                      <label htmlFor="tax-preview-date" className="block text-xs font-semibold text-pebble">
                        {t.finance.taxPreviewDateLabel}
                      </label>
                      <input
                        id="tax-preview-date"
                        type="date"
                        value={previewTransDate}
                        onChange={(e) => {
                          setPreviewTransDate(e.target.value);
                          if (previewError) setPreviewError(null);
                        }}
                        aria-invalid={previewError?.field === "date"}
                        aria-describedby={previewError?.field === "date" ? "tax-preview-error" : undefined}
                        className={`font-code mt-1 h-9 w-full rounded-sm border bg-surface px-2.5 text-sm tabular-nums text-ink ${
                          previewError?.field === "date" ? "border-danger" : "border-control"
                        }`}
                      />
                    </div>
                  </div>

                  <div className="space-y-1.5">
                    <label className="flex cursor-pointer items-center gap-2 text-xs text-ink">
                      <input
                        id="tax-preview-npwp"
                        type="checkbox"
                        checked={previewHasNpwp}
                        onChange={(e) => setPreviewHasNpwp(e.target.checked)}
                        className="h-4 w-4 rounded-xs accent-ink"
                      />
                      <span>{t.finance.taxPreviewNpwpCheck}</span>
                    </label>
                    <label className="flex cursor-pointer items-center gap-2 text-xs text-ink">
                      <input
                        id="tax-preview-evidence"
                        type="checkbox"
                        checked={previewEvidenceProvided}
                        onChange={(e) => setPreviewEvidenceProvided(e.target.checked)}
                        className="h-4 w-4 rounded-xs accent-ink"
                      />
                      <span>{t.finance.taxPreviewEvidenceCheck}</span>
                    </label>
                  </div>

                  <button
                    type="submit"
                    disabled={previewBusy}
                    className="inline-flex min-h-9 items-center rounded-sm bg-ink px-3.5 text-xs font-semibold text-canvas hover:bg-inkline disabled:opacity-60"
                  >
                    {previewBusy ? t.finance.taxPreviewBusy : t.finance.taxPreviewButton}
                  </button>

                  {previewError ? (
                    <p id="tax-preview-error" role="alert" className="text-xs font-medium text-danger">
                      {previewError.message}
                    </p>
                  ) : null}

                  {previewResult ? (
                    <div
                      data-testid="tax-preview-result"
                      className={`space-y-1 rounded-sm border p-3 text-xs ${
                        previewResult.isBlocked
                          ? "bg-danger-wash text-danger"
                          : "bg-ok-wash text-ok"
                      }`}
                    >
                      <div>
                        {t.finance.taxPreviewBaseLabel}:{" "}
                        <span className="font-code font-semibold tabular-nums whitespace-nowrap">
                          {formatIdr(Number(previewResult.taxableBaseAmount))}
                        </span>
                      </div>
                      <div>
                        {t.finance.taxPreviewTaxLabel}:{" "}
                        <span className="font-code font-semibold tabular-nums whitespace-nowrap">
                          {formatIdr(Number(previewResult.taxAmount))}
                        </span>
                      </div>
                      <div>
                        {t.finance.taxPreviewRateLabel}:{" "}
                        <span className="font-code font-semibold tabular-nums whitespace-nowrap">
                          {Number(previewResult.effectiveRatePercent)}%
                        </span>
                      </div>
                      {previewResult.isBlocked ? (
                        <div className="font-semibold">
                          {t.finance.taxPreviewBlockedLabel}: {previewResult.blockedReason}
                        </div>
                      ) : null}
                    </div>
                  ) : null}
                </form>
              </div>

              <div className="space-y-3 p-4">
                <ul className="space-y-2">
                  {taxData.items.map((tc) => (
                    <li
                      key={tc.taxCodeId}
                      className="rounded-sm border border-hairline bg-canvas p-2.5 text-xs"
                    >
                      <div className="flex flex-wrap items-center justify-between gap-2">
                        <span className="font-code font-semibold whitespace-nowrap text-ink">{tc.code}</span>
                        <span className="font-code tabular-nums whitespace-nowrap text-ink">
                          {Number(tc.nominalRatePercent)}% ({Number(tc.taxableBaseRatioNumerator)}/{Number(tc.taxableBaseRatioDenominator)} DPP)
                        </span>
                      </div>
                      <div className="mt-0.5 text-pebble">{tc.name}</div>
                      <div className="mt-1 text-pebble">
                        {tc.effectiveFrom} — {tc.supersededOn
                          ? (locale === "id-ID" ? `Diganti mulai ${tc.supersededOn}` : `Replaced from ${tc.supersededOn}`)
                          : tc.effectiveTo ?? (locale === "id-ID" ? "Tanpa batas" : "Open-ended")}
                        {tc.evidenceDocumentType ? ` · ${tc.evidenceDocumentType}` : ""}
                        {" · "}{tc.status === "PENDING_APPROVAL"
                          ? (locale === "id-ID" ? "Menunggu persetujuan" : "Pending approval")
                          : tc.status}
                      </div>
                      <div className="mt-1 break-words text-pebble">
                        {tc.taxFamily} · {t.finance.taxDirectionLabels[tc.direction] ?? tc.direction}
                        {" · "}{t.finance.taxTreatmentLabels[tc.treatmentClass] ?? tc.treatmentClass}
                        {" · "}{t.finance.taxAccountLabel}: {accountsData.items.find((a) => a.accountId === tc.taxAccountId)?.accountCode ?? tc.taxAccountId ?? "—"}
                        {tc.requiresCounterpartyNpwp ? ` · ${t.finance.requiresNpwpCheck}` : ""}
                      </div>
                      {tc.statutoryReferenceNote && <p className="mt-1 text-pebble">{tc.statutoryReferenceNote}</p>}
                      <div className="mt-1 flex flex-wrap gap-1.5">
                        <span
                          className={`inline-flex items-center gap-1.5 rounded-full px-2.5 py-1 text-xs font-semibold ${
                            tc.reviewStatus === "REVIEWED_INTERNAL"
                              ? "bg-ok-wash text-ok"
                              : "bg-warn-wash text-warn"
                          }`}
                        >
                          {tc.reviewStatus === "REVIEWED_INTERNAL" ? (
                            <CheckCircle2 className="h-3.5 w-3.5 shrink-0" strokeWidth={1.75} aria-hidden="true" />
                          ) : (
                            <Clock className="h-3.5 w-3.5 shrink-0" strokeWidth={1.75} aria-hidden="true" />
                          )}
                          <span>{t.finance.taxReviewLabels[tc.reviewStatus] ?? tc.reviewStatus}</span>
                        </span>
                      </div>
                      {canApproveTax && tc.status === "PENDING_APPROVAL" && tc.proposedByUserId !== user.userId ? (
                        taxDecision?.id === tc.taxCodeId ? (
                          <div className="mt-2 space-y-2">
                            <label className="block">
                              {locale === "id-ID" ? "Alasan keputusan" : "Decision reason"}
                              <input value={taxDecision.note} maxLength={300} disabled={taxDecisionBusy}
                                onChange={(e) => setTaxDecision({ id: tc.taxCodeId, note: e.target.value })}
                                className="mt-1 min-h-10 w-full rounded-sm border border-control bg-surface px-3 text-sm text-ink" />
                            </label>
                            {taxDecision.error && <p role="alert" className="text-danger">{taxDecision.error}</p>}
                            <div className="flex flex-wrap gap-2">
                              <button type="button" disabled={taxDecisionBusy || !taxDecision.note.trim()}
                                onClick={() => void handleTaxDecision(true)}
                                className="min-h-9 rounded-sm bg-ink px-3 text-canvas disabled:opacity-60">
                                {locale === "id-ID" ? "Setujui" : "Approve"}
                              </button>
                              <button type="button" disabled={taxDecisionBusy || !taxDecision.note.trim()}
                                onClick={() => void handleTaxDecision(false)}
                                className="min-h-9 rounded-sm border border-control px-3 text-ink disabled:opacity-60">
                                {locale === "id-ID" ? "Tolak" : "Reject"}
                              </button>
                            </div>
                          </div>
                        ) : (
                          <button type="button" disabled={taxDecisionBusy}
                            onClick={() => setTaxDecision({ id: tc.taxCodeId, note: "" })}
                            className="mt-2 min-h-9 rounded-sm border border-control px-3 text-ink">
                            {locale === "id-ID" ? "Tinjau versi" : "Review version"}
                          </button>
                        )
                      ) : null}
                    </li>
                  ))}
                </ul>

                {canManageConfig ? (
                  <form onSubmit={handleCreateTaxCode} noValidate className="space-y-2.5 border-t border-hairline pt-3">
                    <h3 className="text-xs font-semibold text-ink">{t.finance.addTaxCodeTitle}</h3>
                    <div className="grid grid-cols-1 gap-2.5 sm:grid-cols-2">
                      <div>
                        <label htmlFor="new-tax-code" className="block text-xs font-semibold text-pebble">
                          {t.finance.taxCodeLabel}
                        </label>
                        <input
                          id="new-tax-code"
                          type="text"
                          value={newTaxCode}
                          onChange={(e) => {
                            setNewTaxCode(e.target.value);
                            if (taxCreateError) setTaxCreateError(null);
                          }}
                          placeholder="PPN-OUT-0"
                          aria-invalid={taxCreateError?.field === "code"}
                          aria-describedby={taxCreateError?.field === "code" ? "tax-create-error" : undefined}
                          className={`font-code mt-1 h-9 w-full rounded-sm border bg-surface px-2.5 text-xs text-ink ${
                            taxCreateError?.field === "code" ? "border-danger" : "border-control"
                          }`}
                        />
                      </div>
                      <div>
                        <label htmlFor="new-tax-name" className="block text-xs font-semibold text-pebble">
                          {t.finance.taxNameLabel}
                        </label>
                        <input
                          id="new-tax-name"
                          type="text"
                          value={newTaxName}
                          onChange={(e) => {
                            setNewTaxName(e.target.value);
                            if (taxCreateError) setTaxCreateError(null);
                          }}
                          placeholder="PPN Ekspor 0%"
                          aria-invalid={taxCreateError?.field === "name"}
                          aria-describedby={taxCreateError?.field === "name" ? "tax-create-error" : undefined}
                          className={`mt-1 h-9 w-full rounded-sm border bg-surface px-2.5 text-xs text-ink ${
                            taxCreateError?.field === "name" ? "border-danger" : "border-control"
                          }`}
                        />
                      </div>
                      <div>
                        <label htmlFor="new-tax-family" className="block text-xs font-semibold text-pebble">
                          {t.finance.taxFamilyLabel}
                        </label>
                        <select
                          id="new-tax-family"
                          value={newTaxFamily}
                          onChange={(e) => setNewTaxFamily(e.target.value)}
                          className="mt-1 min-h-10 w-full rounded-sm border border-control bg-surface px-3 text-sm text-ink"
                        >
                          {TAX_FAMILIES.map((fam) => (
                            <option key={fam} value={fam}>
                              {t.finance.taxFamilyLabels[fam] ?? fam}
                            </option>
                          ))}
                        </select>
                      </div>
                      <div>
                        <label htmlFor="new-tax-direction" className="block text-xs font-semibold text-pebble">
                          {t.finance.taxDirectionLabel}
                        </label>
                        <select
                          id="new-tax-direction"
                          value={newTaxDirection}
                          onChange={(e) => setNewTaxDirection(e.target.value)}
                          className="mt-1 min-h-10 w-full rounded-sm border border-control bg-surface px-3 text-sm text-ink"
                        >
                          {TAX_DIRECTIONS.map((dir) => (
                            <option key={dir} value={dir}>
                              {t.finance.taxDirectionLabels[dir] ?? dir}
                            </option>
                          ))}
                        </select>
                      </div>
                      <div>
                        <label htmlFor="new-tax-treatment" className="block text-xs font-semibold text-pebble">
                          {t.finance.taxTreatmentLabel}
                        </label>
                        <select
                          id="new-tax-treatment"
                          value={newTaxTreatment}
                          onChange={(e) => setNewTaxTreatment(e.target.value)}
                          className="mt-1 min-h-10 w-full rounded-sm border border-control bg-surface px-3 text-sm text-ink"
                        >
                          {TAX_TREATMENTS.map((trt) => (
                            <option key={trt} value={trt}>
                              {t.finance.taxTreatmentLabels[trt] ?? trt}
                            </option>
                          ))}
                        </select>
                      </div>
                      <div>
                        <label htmlFor="new-tax-rate" className="block text-xs font-semibold text-pebble">
                          {t.finance.nominalRateLabel}
                        </label>
                        <input
                          id="new-tax-rate"
                          type="number"
                          min="0"
                          max="100"
                          step="0.0001"
                          value={newTaxRate}
                          onChange={(e) => {
                            setNewTaxRate(e.target.value);
                            if (taxCreateError) setTaxCreateError(null);
                          }}
                          aria-invalid={taxCreateError?.field === "rate"}
                          aria-describedby={taxCreateError?.field === "rate" ? "tax-create-error" : undefined}
                          className={`font-code mt-1 h-9 w-full rounded-sm border bg-surface px-2.5 text-right text-xs tabular-nums text-ink ${
                            taxCreateError?.field === "rate" ? "border-danger" : "border-control"
                          }`}
                        />
                      </div>
                      <div>
                        <label htmlFor="new-tax-dpp-num" className="block text-xs font-semibold text-pebble">
                          {t.finance.dppNumeratorLabel} / {t.finance.dppDenominatorLabel}
                        </label>
                        <div className="mt-1 flex gap-1.5">
                          <input
                            id="new-tax-dpp-num"
                            type="number"
                            min="1"
                            value={newTaxDppNum}
                            onChange={(e) => {
                              setNewTaxDppNum(e.target.value);
                              if (taxCreateError) setTaxCreateError(null);
                            }}
                            aria-invalid={taxCreateError?.field === "dppNum"}
                            aria-describedby={taxCreateError?.field === "dppNum" ? "tax-create-error" : undefined}
                            className={`font-code h-9 w-full rounded-sm border bg-surface px-2 text-xs tabular-nums text-ink ${
                              taxCreateError?.field === "dppNum" ? "border-danger" : "border-control"
                            }`}
                          />
                          <input
                            id="new-tax-dpp-den"
                            aria-label={t.finance.dppDenominatorLabel}
                            type="number"
                            min="1"
                            value={newTaxDppDen}
                            onChange={(e) => {
                              setNewTaxDppDen(e.target.value);
                              if (taxCreateError) setTaxCreateError(null);
                            }}
                            aria-invalid={taxCreateError?.field === "dppDen"}
                            aria-describedby={taxCreateError?.field === "dppDen" ? "tax-create-error" : undefined}
                            className={`font-code h-9 w-full rounded-sm border bg-surface px-2 text-xs tabular-nums text-ink ${
                              taxCreateError?.field === "dppDen" ? "border-danger" : "border-control"
                            }`}
                          />
                        </div>
                      </div>
                      <div>
                        <label htmlFor="new-tax-eff-from" className="block text-xs font-semibold text-pebble">
                          {t.finance.effectiveFromLabel}
                        </label>
                        <input
                          id="new-tax-eff-from"
                          type="date"
                          value={newTaxEffFrom}
                          onChange={(e) => {
                            setNewTaxEffFrom(e.target.value);
                            if (taxCreateError) setTaxCreateError(null);
                          }}
                          aria-invalid={taxCreateError?.field === "effFrom"}
                          aria-describedby={taxCreateError?.field === "effFrom" ? "tax-create-error" : undefined}
                          className={`font-code mt-1 h-9 w-full rounded-sm border bg-surface px-2 text-xs tabular-nums text-ink ${
                            taxCreateError?.field === "effFrom" ? "border-danger" : "border-control"
                          }`}
                        />
                      </div>
                      <label className="block text-xs font-semibold text-pebble">
                        {locale === "id-ID" ? "Berlaku sampai" : "Effective to"}
                        <input type="date" min={newTaxEffFrom || undefined} value={newTaxEffTo}
                          onChange={(e) => setNewTaxEffTo(e.target.value)}
                          className="mt-1 min-h-10 w-full rounded-sm border border-control bg-surface px-3 text-sm text-ink" />
                      </label>
                      <div className="sm:col-span-2">
                        <label htmlFor="new-tax-account" className="block text-xs font-semibold text-pebble">
                          {t.finance.taxAccountLabel}
                        </label>
                        <select
                          id="new-tax-account"
                          value={newTaxAccountId}
                          onChange={(e) => setNewTaxAccountId(e.target.value)}
                          className="mt-1 min-h-10 w-full rounded-sm border border-control bg-surface px-3 text-sm text-ink"
                        >
                          <option value="">{t.finance.noAccountOption}</option>
                          {postableAccounts.map((a) => (
                            <option key={a.accountId} value={a.accountId}>
                              {a.accountCode} — {a.name}
                            </option>
                          ))}
                        </select>
                      </div>
                      <div className="sm:col-span-2">
                        <label htmlFor="new-tax-note" className="block text-xs font-semibold text-pebble">
                          {t.finance.taxNoteLabel}
                        </label>
                        <input
                          id="new-tax-note"
                          type="text"
                          value={newTaxNote}
                          onChange={(e) => setNewTaxNote(e.target.value)}
                          className="mt-1 min-h-10 w-full rounded-sm border border-control bg-surface px-3 text-sm text-ink"
                        />
                      </div>
                    </div>

                    {newTaxReqEvidence ? (
                      <label className="block text-xs font-semibold text-pebble">
                        {locale === "id-ID" ? "Jenis dokumen bukti" : "Evidence document type"}
                        <input value={newTaxEvidenceType} maxLength={80}
                          onChange={(e) => setNewTaxEvidenceType(e.target.value)}
                          className="mt-1 min-h-10 w-full rounded-sm border border-control bg-surface px-3 text-sm text-ink" />
                      </label>
                    ) : null}

                    <div className="flex flex-wrap gap-4 text-xs text-ink">
                      <label className="flex cursor-pointer items-center gap-2">
                        <input
                          type="checkbox"
                          checked={newTaxReqEvidence}
                          onChange={(e) => setNewTaxReqEvidence(e.target.checked)}
                          className="h-4 w-4 rounded-xs accent-ink"
                        />
                        <span>{t.finance.requiresEvidenceCheck}</span>
                      </label>
                      <label className="flex cursor-pointer items-center gap-2">
                        <input
                          type="checkbox"
                          checked={newTaxReqNpwp}
                          onChange={(e) => setNewTaxReqNpwp(e.target.checked)}
                          className="h-4 w-4 rounded-xs accent-ink"
                        />
                        <span>{t.finance.requiresNpwpCheck}</span>
                      </label>
                    </div>

                    {taxCreateError ? (
                      <p id="tax-create-error" role="alert" className="text-xs font-medium text-danger">
                        {taxCreateError.message}
                      </p>
                    ) : null}

                    <button
                      type="submit"
                      disabled={taxCreateBusy}
                      className="inline-flex min-h-9 items-center rounded-sm bg-ink px-3.5 text-xs font-semibold text-canvas hover:bg-inkline disabled:opacity-60"
                    >
                      {taxCreateBusy ? t.finance.createTaxBusy : (locale === "id-ID" ? "Ajukan versi" : "Propose version")}
                    </button>
                  </form>
                ) : null}
              </div>
            </div>
          </section>
        </div>
      ) : null}
    </div>
  );
}

export default function FinancePage() {
  const params = useParams<{ tenantId: string; entityId: string }>();
  const tenantId = typeof params?.tenantId === "string" ? params.tenantId : "";
  const entityId = typeof params?.entityId === "string" ? params.entityId : "";

  return <FinanceSheet key={`${tenantId}:${entityId}`} tenantId={tenantId} entityId={entityId} />;
}
