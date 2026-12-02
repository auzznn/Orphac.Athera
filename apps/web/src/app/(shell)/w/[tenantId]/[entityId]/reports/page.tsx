"use client";

import React, { useCallback, useEffect, useMemo, useState } from "react";
import { BudgetVsActualPanel } from "@/components/BudgetVsActualPanel";
import { FxRevaluationPanel } from "@/components/FxRevaluationPanel";
import Link from "next/link";
import { useParams } from "next/navigation";
import {
  AlertCircle,
  ArrowLeft,
  CheckCircle2,
  ChevronDown,
  Clock,
  Download,
  FileSearch,
  Lock,
  RefreshCw,
  RotateCcw,
  ShieldAlert,
  X,
} from "lucide-react";
import {
  AccountingReportsOverviewResponse,
  AccountLedgerDrilldownResponse,
  AgingBucketTotalsDto,
  ApiProblemError,
  acknowledgeDispatchedUninvoiced,
  acknowledgeStandardCostVariance,
  cancelReopenRequest,
  CloseChecklistDto,
  closeReportPeriod,
  decideReopenRequest,
  dimensionsApi,
  DimensionValueDto,
  fetchCloseChecklist,
  listReopenRequests,
  ReopenRequestDto,
  fetchAccountingReportsOverview,
  fetchAccountLedgerDrilldown,
  getTrialBalanceCsvUrl,
  lockReportPeriod,
  reopenReportPeriod,
  ReportPeriodDto,
} from "@/lib/api/client";
import { useLocale } from "@/lib/i18n/LocaleProvider";
import { formatIdr, formatJakartaDateTime } from "@/lib/i18n/messages";

type ActiveTab = "reconciliation-close" | "trial-balance" | "statements" | "aging";
type PeriodDrawerAction = "close" | "lock" | "reopen";

function formatNumber(n: number | string | undefined): number {
  const v = typeof n === "number" ? n : Number(n ?? 0);
  return Number.isFinite(v) ? v : 0;
}

function humanizeCode(code: string): string {
  return code
    .toLowerCase()
    .split("_")
    .filter(Boolean)
    .map((part) => part.charAt(0).toUpperCase() + part.slice(1))
    .join(" ");
}

export default function AccountingReportsPage() {
  const params = useParams<{ tenantId: string; entityId: string }>();
  const tenantId = params?.tenantId ?? "";
  const entityId = params?.entityId ?? "";
  const { locale, t } = useLocale();
  const tr = t.reports;

  const [overview, setOverview] = useState<AccountingReportsOverviewResponse | null>(null);
  const [selectedPeriodId, setSelectedPeriodId] = useState<string>("");
  const [selectedFromPeriodId, setSelectedFromPeriodId] = useState<string>("");
  const [dimensions, setDimensions] = useState<DimensionValueDto[]>([]);
  const [selectedDepartmentId, setSelectedDepartmentId] = useState<string>("");
  const [selectedGroupBy, setSelectedGroupBy] = useState<string>("");
  const [activeTab, setActiveTab] = useState<ActiveTab>("reconciliation-close");
  const [loading, setLoading] = useState(true);
  const [errorMessage, setErrorMessage] = useState<string | null>(null);
  const [successMessage, setSuccessMessage] = useState<string | null>(null);

  // Drilldown state
  const [drilldownAccountId, setDrilldownAccountId] = useState<string | null>(null);
  const [drilldownData, setDrilldownData] = useState<AccountLedgerDrilldownResponse | null>(null);
  const [drilldownLoading, setDrilldownLoading] = useState(false);

  // Period action drawer state
  const [drawerAction, setDrawerAction] = useState<PeriodDrawerAction | null>(null);
  const [drawerPeriod, setDrawerPeriod] = useState<ReportPeriodDto | null>(null);
  const [drawerNote, setDrawerNote] = useState("");
  const [checklist, setChecklist] = useState<CloseChecklistDto | null>(null);
  const [ackNote, setAckNote] = useState("");
  const [varianceNote, setVarianceNote] = useState("");
  const [ackBusy, setAckBusy] = useState(false);
  const [reopenRequests, setReopenRequests] = useState<ReopenRequestDto[]>([]);
  const [decisionNotes, setDecisionNotes] = useState<Record<string, string>>({});
  const [requestBusyId, setRequestBusyId] = useState<string | null>(null);
  const [drawerBusy, setDrawerBusy] = useState(false);

  const resolveError = useCallback(
    (err: unknown): string => {
      const apiErr = err as Partial<ApiProblemError> | null;
      if (apiErr?.errorCode && tr.errors[apiErr.errorCode]) {
        return tr.errors[apiErr.errorCode];
      }
      if (apiErr?.detail) {
        return apiErr.detail;
      }
      if (err instanceof Error) {
        return err.message;
      }
      return t.login.errors.unknown;
    },
    [t.login.errors.unknown, tr.errors],
  );

  useEffect(() => {
    if (!tenantId || !entityId) return;
    let cancelled = false;
    dimensionsApi(tenantId, entityId)
      .list()
      .then((res) => { if (!cancelled) setDimensions(res.items.filter((d) => d.status === "ACTIVE" && d.isEligibleForCurrentEntity)); })
      .catch(() => { /* dimensions optional for reports */ });
    return () => { cancelled = true; };
  }, [tenantId, entityId]);

  const buildReportQuery = useCallback(
    (periodId?: string) => {
      if (!periodId && !selectedFromPeriodId && !selectedDepartmentId && !selectedGroupBy) return undefined;
      return {
        toPeriodId: periodId || undefined,
        fromPeriodId: selectedFromPeriodId || undefined,
        departmentId: selectedDepartmentId || undefined,
        groupByDimension: selectedGroupBy || undefined,
      };
    },
    [selectedDepartmentId, selectedFromPeriodId, selectedGroupBy],
  );

  const loadOverview = useCallback(
    async (periodId?: string) => {
      if (!tenantId || !entityId) return;
      setLoading(true);
      setErrorMessage(null);
      try {
        const data = await fetchAccountingReportsOverview(
          tenantId,
          entityId,
          buildReportQuery(periodId),
        );
        setOverview(data);
      } catch (err) {
        setErrorMessage(resolveError(err));
      } finally {
        setLoading(false);
      }
    },
    [buildReportQuery, entityId, resolveError, tenantId],
  );

  useEffect(() => {
    if (!tenantId || !entityId) return;
    let cancelled = false;
    fetchAccountingReportsOverview(
      tenantId,
      entityId,
      buildReportQuery(selectedPeriodId || undefined),
    )
      .then((data) => {
        if (cancelled) return;
        setOverview(data);
        setErrorMessage(null);
      })
      .catch((err) => {
        if (!cancelled) setErrorMessage(resolveError(err));
      })
      .finally(() => {
        if (!cancelled) setLoading(false);
      });
    return () => {
      cancelled = true;
    };
  }, [buildReportQuery, entityId, resolveError, selectedPeriodId, tenantId]);

  const activePeriodId = selectedPeriodId || overview?.toPeriodId || overview?.trialBalance.periodId || "";
  const toPeriod = overview?.periods.find((p) => p.periodId === activePeriodId);
  // From-period options: same fiscal year, not after the to-period (server enforces the same rule).
  const fromOptions = (overview?.periods ?? [])
    .filter(
      (p) =>
        toPeriod &&
        Number(p.fiscalYear) === Number(toPeriod.fiscalYear) &&
        Number(p.periodNumber) <= Number(toPeriod.periodNumber),
    )
    .slice()
    .reverse();
  const activeFromPeriodId = selectedFromPeriodId || overview?.fromPeriodId || activePeriodId;

  const openDrilldown = useCallback(
    async (accountId: string) => {
      if (!tenantId || !entityId) return;
      setDrilldownAccountId(accountId);
      setDrilldownLoading(true);
      setDrilldownData(null);
      setErrorMessage(null);
      try {
        const range = overview?.trialBalance
          ? { fromDate: overview.trialBalance.startDate, toDate: overview.trialBalance.endDate }
          : undefined;
        const result = await fetchAccountLedgerDrilldown(tenantId, entityId, accountId, range);
        setDrilldownData(result);
      } catch (err) {
        setErrorMessage(resolveError(err));
      } finally {
        setDrilldownLoading(false);
      }
    },
    [entityId, overview, resolveError, tenantId],
  );

  const openPeriodDrawer = (action: PeriodDrawerAction, period: ReportPeriodDto) => {
    setDrawerAction(action);
    setDrawerPeriod(period);
    setDrawerNote("");
    setSuccessMessage(null);
    setErrorMessage(null);
    setChecklist(null);
    setAckNote("");
    setVarianceNote("");
    if (action === "close") {
      fetchCloseChecklist(tenantId, entityId, period.periodId)
        .then(setChecklist)
        .catch((err) => setErrorMessage(resolveError(err)));
    }
  };

  const reloadRequests = useCallback(() => {
    if (!tenantId || !entityId) return;
    listReopenRequests(tenantId, entityId)
      .then((res) => setReopenRequests(res.items))
      .catch(() => setReopenRequests([]));
  }, [entityId, tenantId]);

  useEffect(() => {
    reloadRequests();
  }, [reloadRequests]);

  const handleAcknowledge = async (standardCost = false) => {
    if (!drawerPeriod) return;
    const note = standardCost ? varianceNote : ackNote;
    if (!note.trim()) {
      setErrorMessage(tr.close.ackNoteRequired);
      return;
    }
    setAckBusy(true);
    setErrorMessage(null);
    try {
      if (standardCost) {
        await acknowledgeStandardCostVariance(tenantId, entityId, drawerPeriod.periodId, note.trim());
        setVarianceNote("");
      } else {
        await acknowledgeDispatchedUninvoiced(tenantId, entityId, drawerPeriod.periodId, note.trim());
        setAckNote("");
      }
      setChecklist(await fetchCloseChecklist(tenantId, entityId, drawerPeriod.periodId));
    } catch (err) {
      setErrorMessage(resolveError(err));
    } finally {
      setAckBusy(false);
    }
  };

  const handleRequestAction = async (request: ReopenRequestDto, action: "APPROVED" | "REJECTED" | "CANCEL") => {
    const note = (decisionNotes[request.requestId] ?? "").trim();
    if (action !== "CANCEL" && !note) {
      setErrorMessage(tr.close.decisionNoteRequired);
      return;
    }
    setRequestBusyId(request.requestId);
    setErrorMessage(null);
    setSuccessMessage(null);
    try {
      if (action === "CANCEL") {
        await cancelReopenRequest(tenantId, entityId, request.requestId);
      } else {
        await decideReopenRequest(tenantId, entityId, request.requestId, action, note);
      }
      setDecisionNotes((prev) => ({ ...prev, [request.requestId]: "" }));
      reloadRequests();
      await loadOverview(activePeriodId || undefined);
    } catch (err) {
      setErrorMessage(resolveError(err));
    } finally {
      setRequestBusyId(null);
    }
  };

  const handleDrawerSubmit = async (e: React.FormEvent) => {
    e.preventDefault();
    if (!drawerAction || !drawerPeriod) return;
    setDrawerBusy(true);
    setErrorMessage(null);
    setSuccessMessage(null);
    try {
      if (drawerAction === "close") {
        await closeReportPeriod(tenantId, entityId, drawerPeriod.periodId, {
          note: drawerNote.trim() || null,
        });
        setSuccessMessage(tr.successClosed);
      } else if (drawerAction === "lock") {
        await lockReportPeriod(tenantId, entityId, drawerPeriod.periodId, {
          note: drawerNote.trim() || null,
        });
        setSuccessMessage(tr.successLocked);
      } else {
        await reopenReportPeriod(tenantId, entityId, drawerPeriod.periodId, {
          reason: drawerNote.trim(),
        });
        setSuccessMessage(tr.successReopened);
        reloadRequests();
      }
      setDrawerAction(null);
      setDrawerPeriod(null);
      setDrawerNote("");
      await loadOverview(activePeriodId || undefined);
    } catch (err) {
      setErrorMessage(resolveError(err));
    } finally {
      setDrawerBusy(false);
    }
  };

  const varianceCount = useMemo(
    () => (overview?.reconciliations ?? []).filter((r) => r.status !== "RECONCILED").length,
    [overview?.reconciliations],
  );

  const canAnyPeriodAction = Boolean(overview?.canClosePeriod || overview?.canLockOrReopen);
  const csvHref = getTrialBalanceCsvUrl(tenantId, entityId, activePeriodId || undefined);

  const formatSourceLabel = (moduleCode: string, docTypeCode: string) => {
    const mod = tr.sourceModuleLabels[moduleCode] ?? humanizeCode(moduleCode);
    const doc = tr.sourceDocumentTypeLabels[docTypeCode] ?? humanizeCode(docTypeCode);
    return `${mod} · ${doc}`;
  };

  const renderPeriodStatusBadge = (status: string) => {
    const label = tr.statusLabels[status] ?? status;
    if (status === "OPEN") {
      return (
        <span className="inline-flex items-center gap-1.5 rounded-full bg-ok-wash px-2.5 py-1 text-xs font-semibold text-ok whitespace-nowrap">
          <CheckCircle2 className="h-3.5 w-3.5 shrink-0" strokeWidth={1.75} aria-hidden="true" />
          {label}
        </span>
      );
    }
    if (status === "CLOSED") {
      return (
        <span className="inline-flex items-center gap-1.5 rounded-full bg-warn-wash px-2.5 py-1 text-xs font-semibold text-warn whitespace-nowrap">
          <Clock className="h-3.5 w-3.5 shrink-0" strokeWidth={1.75} aria-hidden="true" />
          {label}
        </span>
      );
    }
    return (
      <span className="inline-flex items-center gap-1.5 rounded-full bg-danger-wash px-2.5 py-1 text-xs font-semibold text-danger whitespace-nowrap">
        <Lock className="h-3.5 w-3.5 shrink-0" strokeWidth={1.75} aria-hidden="true" />
        {label}
      </span>
    );
  };

  const renderAgingCard = (title: string, aging: AgingBucketTotalsDto) => (
    <div className="overflow-hidden rounded-md border border-hairline bg-surface">
      <div className="flex items-baseline justify-between gap-2 border-b border-hairline bg-canvas px-4 py-2.5">
        <h3 className="text-sm font-semibold text-ink">{title}</h3>
        <span className="font-code text-xs tabular-nums text-pebble whitespace-nowrap">
          {aging.openItemCount} {tr.agingOpenCountSuffix}
        </span>
      </div>
      <dl className="divide-y divide-hairline px-4 py-2 text-sm">
        {[
          [tr.agingCurrent, aging.currentAmount],
          [tr.aging1To30, aging.days1To30Amount],
          [tr.aging31To60, aging.days31To60Amount],
          [tr.aging61To90, aging.days61To90Amount],
          [tr.agingOver90, aging.over90Amount],
        ].map(([label, amount]) => (
          <div key={String(label)} className="flex items-center justify-between gap-2 py-2">
            <dt className="text-pebble">{label}</dt>
            <dd className="font-code tabular-nums text-ink whitespace-nowrap">
              {formatIdr(formatNumber(amount as number | string))}
            </dd>
          </div>
        ))}
        <div className="flex items-center justify-between gap-2 pt-3 pb-1 font-semibold">
          <dt className="text-ink">{tr.agingTotalOpen}</dt>
          <dd className="font-code tabular-nums text-ink whitespace-nowrap">
            {formatIdr(formatNumber(aging.totalOpenAmount))}
          </dd>
        </div>
      </dl>
    </div>
  );

  return (
    <div className="mx-auto max-w-7xl space-y-5 px-4 py-5 sm:px-6">
      {/* Header */}
      <div className="flex flex-col gap-3">
        <div className="min-w-0 space-y-1">
          <Link
            href={`/w/${tenantId}/${entityId}`}
            className="inline-flex min-h-9 items-center gap-1.5 text-xs font-medium text-cobalt-deep hover:underline"
          >
            <ArrowLeft className="h-3.5 w-3.5" strokeWidth={1.75} aria-hidden="true" />
            {tr.backToEntity}
          </Link>
          <h1 className="font-display text-2xl font-medium tracking-[-0.02em] text-ink">
            {tr.heading}
          </h1>
          <p className="text-sm text-pebble">{tr.lead}</p>
        </div>

        <div className="flex flex-wrap items-center gap-2">
          {overview && fromOptions.length > 0 && (
            <>
              <label className="flex items-center gap-2 text-xs text-pebble">
                <span>{tr.range.fromLabel}</span>
                <select
                  aria-label={tr.range.fromLabel}
                  value={activeFromPeriodId}
                  onChange={(e) => {
                    setSelectedPeriodId(activePeriodId);
                    setSelectedFromPeriodId(e.target.value);
                  }}
                  className="min-h-10 rounded-sm border border-control bg-surface px-3 py-1.5 text-sm font-medium text-ink"
                >
                  {fromOptions.map((p) => (
                    <option key={p.periodId} value={p.periodId}>
                      {p.periodCode}
                    </option>
                  ))}
                </select>
              </label>
              <button
                type="button"
                onClick={() => {
                  setSelectedPeriodId(activePeriodId);
                  setSelectedFromPeriodId(fromOptions[0]?.periodId ?? "");
                }}
                className="inline-flex min-h-9 items-center rounded-sm border border-hairline bg-surface px-3 py-1.5 text-xs font-medium text-ink hover:bg-canvas"
              >
                {tr.range.ytdButton}
              </button>
            </>
          )}
          {overview && overview.periods.length > 0 && (
            <label className="flex items-center gap-2 text-xs text-pebble">
              <span>{tr.range.toLabel}</span>
              <select
                aria-label={tr.range.toLabel}
                value={activePeriodId}
                onChange={(e) => {
                  setSelectedPeriodId(e.target.value);
                  setSelectedFromPeriodId("");
                }}
                className="min-h-10 rounded-sm border border-control bg-surface px-3 py-1.5 text-sm font-medium text-ink"
              >
                {overview.periods.map((p) => (
                  <option key={p.periodId} value={p.periodId}>
                    {p.periodCode} ({tr.statusLabels[p.status] ?? p.status})
                  </option>
                ))}
              </select>
            </label>
          )}

          {dimensions.some((d) => d.dimensionType === "DEPARTMENT") && (
            <select
              aria-label={locale === "id-ID" ? "Filter Departemen" : "Filter Department"}
              value={selectedDepartmentId}
              onChange={(e) => setSelectedDepartmentId(e.target.value)}
              className="min-h-10 rounded-sm border border-control bg-surface px-2.5 py-1.5 text-xs font-medium text-ink"
            >
              <option value="">{locale === "id-ID" ? "Semua Departemen" : "All Departments"}</option>
              {dimensions.filter((d) => d.dimensionType === "DEPARTMENT").map((d) => (
                <option key={d.dimensionValueId} value={d.dimensionValueId}>{d.code} · {d.name}</option>
              ))}
            </select>
          )}

          {dimensions.length > 0 && (
            <select
              aria-label={locale === "id-ID" ? "Kelompokkan Laba Rugi" : "Group P&L By"}
              value={selectedGroupBy}
              onChange={(e) => setSelectedGroupBy(e.target.value)}
              className="min-h-10 rounded-sm border border-control bg-surface px-2.5 py-1.5 text-xs font-medium text-ink"
            >
              <option value="">{locale === "id-ID" ? "Tanpa pengelompokan dimensi" : "No dimension grouping"}</option>
              <option value="DEPARTMENT">{locale === "id-ID" ? "Per Departemen" : "By Department"}</option>
              <option value="BRANCH">{locale === "id-ID" ? "Per Cabang" : "By Branch"}</option>
              <option value="PROJECT">{locale === "id-ID" ? "Per Proyek" : "By Project"}</option>
            </select>
          )}

          <a
            href={csvHref}
            download
            className="inline-flex min-h-9 items-center gap-1.5 rounded-sm border border-hairline bg-surface px-3 py-1.5 text-xs font-medium text-ink hover:bg-canvas"
          >
            <Download className="h-3.5 w-3.5" strokeWidth={1.75} aria-hidden="true" />
            {tr.exportCsvButton}
          </a>

          <button
            type="button"
            onClick={() => void loadOverview(activePeriodId || undefined)}
            disabled={loading}
            className="inline-flex min-h-9 items-center gap-1.5 rounded-sm border border-hairline bg-surface px-3 py-1.5 text-xs font-medium text-ink hover:bg-canvas disabled:opacity-50"
          >
            <RefreshCw
              className={`h-3.5 w-3.5 ${loading ? "animate-spin" : ""}`}
              strokeWidth={1.75}
              aria-hidden="true"
            />
            {tr.refreshButton}
          </button>
        </div>
      </div>

      {/* Read-only notice */}
      {overview && !canAnyPeriodAction && (
        <div
          role="status"
          className="flex items-start gap-2.5 rounded-sm bg-warn-wash px-3.5 py-3 text-xs text-warn"
        >
          <ShieldAlert className="mt-0.5 h-4 w-4 shrink-0" strokeWidth={1.75} aria-hidden="true" />
          <p>{tr.readOnlyNotice}</p>
        </div>
      )}

      {/* Collapsible OD-11 / OD-13 governance notice */}
      <details className="rounded-md border border-hairline bg-canvas px-3.5 py-2.5 text-xs">
        <summary className="flex cursor-pointer list-none items-center justify-between gap-2 font-medium text-ink">
          <span>{tr.governanceTitle}</span>
          <ChevronDown
            className="h-4 w-4 shrink-0 text-pebble"
            strokeWidth={1.75}
            aria-hidden="true"
          />
        </summary>
        <p className="mt-2 leading-relaxed text-pebble">{tr.governanceBody}</p>
      </details>

      {/* Feedback alerts */}
      {errorMessage && (
        <div
          role="alert"
          className="flex items-start gap-2 rounded-sm bg-danger-wash px-3.5 py-3 text-sm text-danger"
        >
          <AlertCircle className="mt-0.5 h-4 w-4 shrink-0" strokeWidth={1.75} aria-hidden="true" />
          <span>{errorMessage}</span>
        </div>
      )}

      {successMessage && (
        <div
          role="status"
          className="flex items-start gap-2 rounded-sm bg-ok-wash px-3.5 py-2.5 text-sm text-ok"
        >
          <CheckCircle2 className="mt-0.5 h-4 w-4 shrink-0" strokeWidth={1.75} aria-hidden="true" />
          <span>{successMessage}</span>
        </div>
      )}

      {/* 4 Baseline-Aligned KPI Strip (Joined Single-Sheet Hairline) */}
      {overview && (
        <section
          aria-label={tr.kpiAriaLabel}
          className="grid grid-cols-1 divide-y divide-hairline overflow-hidden rounded-md border border-hairline bg-surface sm:grid-cols-2 lg:grid-cols-4 lg:divide-x lg:divide-y-0"
        >
          <div className="flex flex-col justify-between p-4">
            <p className="text-xs font-medium text-pebble">{tr.kpiTbBalanceLabel}</p>
            <p className="mt-2 font-code text-lg font-semibold tabular-nums text-ink whitespace-nowrap">
              {formatIdr(formatNumber(overview.trialBalance.totalEndingDebit))}
            </p>
            <div className="mt-2 flex items-center gap-1.5 text-xs">
              {overview.trialBalance.isBalanced ? (
                <span className="inline-flex items-center gap-1.5 rounded-full bg-ok-wash px-2.5 py-1 text-xs font-semibold text-ok">
                  <CheckCircle2 className="h-3.5 w-3.5" strokeWidth={1.75} aria-hidden="true" />
                  {tr.kpiTbBalancedBadge}
                </span>
              ) : (
                <span className="inline-flex items-center gap-1.5 rounded-full bg-danger-wash px-2.5 py-1 text-xs font-semibold text-danger">
                  <AlertCircle className="h-3.5 w-3.5" strokeWidth={1.75} aria-hidden="true" />
                  {tr.kpiTbUnbalancedBadge}
                </span>
              )}
            </div>
          </div>

          <div className="flex flex-col justify-between p-4">
            <p className="text-xs font-medium text-pebble">{tr.kpiNetIncomeLabel}</p>
            <p className="mt-2 font-code text-lg font-semibold tabular-nums text-ink whitespace-nowrap">
              {formatIdr(formatNumber(overview.profitAndLoss.netIncome))}
            </p>
            <p className="mt-2 font-code text-xs tabular-nums text-pebble">
              {overview.trialBalance.periodCode}
            </p>
          </div>

          <div className="flex flex-col justify-between p-4">
            <p className="text-xs font-medium text-pebble">{tr.kpiTotalAssetsLabel}</p>
            <p className="mt-2 font-code text-lg font-semibold tabular-nums text-ink whitespace-nowrap">
              {formatIdr(formatNumber(overview.balanceSheet.totalAssets))}
            </p>
            <div className="mt-2 flex items-center gap-1.5 text-xs">
              {overview.balanceSheet.isBalanced ? (
                <span className="inline-flex items-center gap-1.5 rounded-full bg-ok-wash px-2.5 py-1 text-xs font-semibold text-ok">
                  <CheckCircle2 className="h-3.5 w-3.5" strokeWidth={1.75} aria-hidden="true" />
                  {tr.bsBalancedBadge}
                </span>
              ) : (
                <span className="inline-flex items-center gap-1.5 rounded-full bg-danger-wash px-2.5 py-1 text-xs font-semibold text-danger">
                  <AlertCircle className="h-3.5 w-3.5" strokeWidth={1.75} aria-hidden="true" />
                  {tr.bsUnbalancedBadge}
                </span>
              )}
            </div>
          </div>

          <div className="flex flex-col justify-between p-4">
            <p className="text-xs font-medium text-pebble">{tr.kpiControlStatusLabel}</p>
            <p className="mt-2 font-code text-lg font-semibold tabular-nums text-ink whitespace-nowrap">
              {overview.reconciliations.length - varianceCount}/{overview.reconciliations.length}
            </p>
            <div className="mt-2 flex items-center gap-1.5 text-xs">
              {varianceCount === 0 ? (
                <span className="inline-flex items-center gap-1.5 rounded-full bg-ok-wash px-2.5 py-1 text-xs font-semibold text-ok">
                  <CheckCircle2 className="h-3.5 w-3.5" strokeWidth={1.75} aria-hidden="true" />
                  {tr.kpiAllReconciled}
                </span>
              ) : (
                <span className="inline-flex items-center gap-1.5 rounded-full bg-warn-wash px-2.5 py-1 text-xs font-semibold text-warn">
                  <AlertCircle className="h-3.5 w-3.5" strokeWidth={1.75} aria-hidden="true" />
                  {varianceCount} {tr.kpiVariancesFound}
                </span>
              )}
            </div>
          </div>
        </section>
      )}

      {/* Segmented Tabs */}
      <div
        role="tablist"
        aria-label={tr.heading}
        className="flex flex-wrap gap-x-5 border-b border-hairline"
      >
        {(
          [
            ["reconciliation-close", tr.tabReconciliationClose],
            ["trial-balance", tr.tabTrialBalance],
            ["statements", tr.tabStatements],
            ["aging", tr.tabAgingSummary],
          ] as [ActiveTab, string][]
        ).map(([key, label]) => {
          const active = activeTab === key;
          return (
            <button
              key={key}
              id={`reports-tab-${key}`}
              type="button"
              role="tab"
              aria-selected={active}
              aria-controls={`reports-panel-${key}`}
              onClick={() => setActiveTab(key)}
              className={`min-h-10 -mb-px px-1 pb-2 pt-1 text-left text-[13px] font-semibold sm:text-center ${
                active
                  ? "border-b-2 border-cobalt text-ink"
                  : "border-b-2 border-transparent text-pebble hover:text-ink"
              }`}
            >
              {label}
            </button>
          );
        })}
      </div>

      {/* Period Close / Lock / Reopen Inline Drawer */}
      {drawerAction && drawerPeriod && (
        <form
          onSubmit={handleDrawerSubmit}
          className="space-y-3 rounded-md border border-hairline bg-surface p-4"
        >
          <div className="flex items-center justify-between gap-2">
            <h2 className="text-sm font-semibold text-ink">
              {drawerAction === "close"
                ? `${tr.drawerCloseTitle}: ${drawerPeriod.periodCode}`
                : drawerAction === "lock"
                  ? `${tr.drawerLockTitle}: ${drawerPeriod.periodCode}`
                  : `${tr.drawerReopenTitle}: ${drawerPeriod.periodCode}`}
            </h2>
            <button
              type="button"
              onClick={() => {
                setDrawerAction(null);
                setDrawerPeriod(null);
              }}
              aria-label={tr.drawerCancel}
              className="inline-flex h-9 w-9 items-center justify-center rounded-sm border border-hairline bg-surface text-pebble hover:bg-canvas"
            >
              <X className="h-4 w-4" strokeWidth={1.75} aria-hidden="true" />
            </button>
          </div>

          <div className="space-y-1.5">
            <label
              htmlFor="period-action-note"
              className="block text-xs font-medium text-ink"
            >
              {drawerAction === "reopen" ? tr.drawerReasonLabel : tr.drawerNoteLabel}
            </label>
            <textarea
              id="period-action-note"
              rows={2}
              required={drawerAction === "reopen"}
              value={drawerNote}
              onChange={(e) => setDrawerNote(e.target.value)}
              placeholder={
                drawerAction === "reopen" ? tr.drawerReasonPlaceholder : tr.drawerNotePlaceholder
              }
              className="w-full rounded-sm border border-control bg-surface px-3 py-2 text-sm text-ink"
            />
          </div>

          {drawerAction === "close" && (
            <section aria-label={tr.close.checklistTitle} className="space-y-2">
              <h3 className="text-xs font-semibold text-ink">{tr.close.checklistTitle}</h3>
              {!checklist ? (
                <p className="text-xs text-pebble">{tr.close.checklistLoading}</p>
              ) : (
                <ol className="divide-y divide-hairline rounded-sm border border-hairline">
                  {checklist.items.map((item, idx) => {
                    const ok = item.status === "DONE" || item.status === "NOT_APPLICABLE";
                    const detail =
                      item.code === "PRIOR_PERIODS_CLOSED" && item.detail
                        ? `${tr.close.openPeriodsPrefix} ${item.detail}`
                        : item.detail === "changed_since_acknowledgement"
                          ? tr.close.changedSinceAck
                          : item.code === "CONTROL_RECONCILIATIONS" && item.detail
                            ? `${tr.close.variancesPrefix} ${item.detail}`
                            : item.completedByDisplayName
                              ? `${item.detail} · ${tr.close.completedBy} ${item.completedByDisplayName}${item.completedAtUtc ? ` · ${formatJakartaDateTime(item.completedAtUtc, locale)}` : ""}`
                              : "";
                    return (
                      <li key={item.code} data-checklist-item={item.code} className="flex flex-wrap items-start justify-between gap-2 px-3 py-2 text-xs">
                        <span className="flex items-start gap-2 text-ink">
                          <span className="font-code text-pebble">{idx + 1}.</span>
                          {ok ? (
                            <CheckCircle2 className="mt-0.5 h-3.5 w-3.5 shrink-0 text-ok" strokeWidth={1.75} aria-hidden="true" />
                          ) : (
                            <AlertCircle className={`mt-0.5 h-3.5 w-3.5 shrink-0 ${item.required ? "text-danger" : "text-pebble"}`} strokeWidth={1.75} aria-hidden="true" />
                          )}
                          <span>
                            {tr.close[`item_${item.code}`] ?? item.code}
                            {detail ? <span className="block text-pebble">{detail}</span> : null}
                          </span>
                        </span>
                        <span className="whitespace-nowrap text-pebble">
                          {tr.close[`status_${item.status}`] ?? item.status} · {item.required ? tr.close.required : tr.close.optional}
                        </span>
                      </li>
                    );
                  })}
                </ol>
              )}

              {checklist && checklist.dispatchedUninvoicedLines.length > 0 && (
                <div className="space-y-2 rounded-sm border border-hairline p-3">
                  <h4 className="text-xs font-semibold text-ink">{tr.close.dispatchedTitle}</h4>
                  <div className="overflow-x-auto">
                    <table className="w-full text-left text-xs">
                      <thead className="text-pebble">
                        <tr>
                          <th scope="col" className="py-1 pr-3 font-medium">{tr.close.colShipment}</th>
                          <th scope="col" className="py-1 pr-3 font-medium">{tr.close.colDate}</th>
                          <th scope="col" className="py-1 pr-3 font-medium">{tr.close.colCustomer}</th>
                          <th scope="col" className="py-1 pr-3 font-medium">{tr.close.colItem}</th>
                          <th scope="col" className="py-1 pr-3 text-right font-medium">{tr.close.colOpenQty}</th>
                          <th scope="col" className="py-1 text-right font-medium">{tr.close.colCogs}</th>
                        </tr>
                      </thead>
                      <tbody className="divide-y divide-hairline">
                        {checklist.dispatchedUninvoicedLines.map((l) => (
                          <tr key={l.shipmentLineId}>
                            <td className="py-1 pr-3 font-code">{l.shipmentNumber}</td>
                            <td className="py-1 pr-3 font-code tabular-nums">{l.dispatchDate}</td>
                            <td className="py-1 pr-3">{l.customerName}</td>
                            <td className="py-1 pr-3">{l.itemCode} · {l.itemName}</td>
                            <td className="py-1 pr-3 text-right font-code tabular-nums">{formatNumber(l.uninvoicedQuantity)}</td>
                            <td className="py-1 text-right font-code tabular-nums">{formatIdr(formatNumber(l.uninvoicedCogsAmount))}</td>
                          </tr>
                        ))}
                      </tbody>
                    </table>
                  </div>
                  {checklist.items.find((i) => i.code === "DISPATCHED_UNINVOICED_REVIEWED")?.status === "PENDING" && (
                    <div className="flex flex-wrap items-end gap-2">
                      <label className="min-w-[240px] flex-1 text-xs font-medium text-ink">
                        {tr.close.ackNoteLabel}
                        <input
                          id="dispatched-ack-note"
                          type="text"
                          value={ackNote}
                          onChange={(e) => setAckNote(e.target.value)}
                          className="mt-1 min-h-9 w-full rounded-sm border border-control bg-surface px-3 text-sm text-ink"
                        />
                      </label>
                      <button
                        type="button"
                        onClick={() => void handleAcknowledge()}
                        disabled={ackBusy}
                        className="min-h-9 rounded-sm border border-hairline bg-surface px-3 text-xs font-semibold text-ink hover:bg-canvas disabled:opacity-50"
                      >
                        {ackBusy ? tr.close.ackBusy : tr.close.ackButton}
                      </button>
                    </div>
                  )}
                </div>
              )}

              {checklist && checklist.standardCostVarianceLines?.length > 0 && (
                <section className="space-y-2 rounded-sm border border-hairline p-3" aria-labelledby="standard-cost-review">
                  <h4 id="standard-cost-review" className="text-xs font-semibold text-ink">
                    {locale === "id-ID" ? "Tinjauan varians biaya standar" : "Standard cost variance review"}
                  </h4>
                  <div className="max-h-60 overflow-auto">
                    <table className="w-full text-left text-xs">
                      <thead className="text-pebble">
                        <tr>
                          <th scope="col" className="py-1 pr-2">{locale === "id-ID" ? "Jurnal" : "Journal"}</th>
                          <th scope="col" className="py-1 pr-2">{tr.close.colItem}</th>
                          <th scope="col" className="py-1 pr-2 text-right">Debit</th>
                          <th scope="col" className="py-1 text-right">{locale === "id-ID" ? "Kredit" : "Credit"}</th>
                        </tr>
                      </thead>
                      <tbody className="divide-y divide-hairline">
                        {checklist.standardCostVarianceLines.map((line) => (
                          <tr key={line.lineId}>
                            <td className="py-1 pr-2 font-code">{line.journalNumber}<span className="block text-pebble">{line.postingDate}</span></td>
                            <td className="py-1 pr-2">{line.itemCode}<span className="block text-pebble">{line.description}</span></td>
                            <td className="py-1 pr-2 text-right font-code tabular-nums">{formatNumber(line.debit).toLocaleString(locale, { maximumFractionDigits: 4 })}</td>
                            <td className="py-1 text-right font-code tabular-nums">{formatNumber(line.credit).toLocaleString(locale, { maximumFractionDigits: 4 })}</td>
                          </tr>
                        ))}
                      </tbody>
                    </table>
                  </div>
                  {checklist.items.some((item) => item.code === "STANDARD_COST_VARIANCE_REVIEWED" && item.status === "PENDING") && (
                    <div className="flex flex-wrap items-end gap-2">
                      <label className="min-w-[240px] flex-1 text-xs font-medium text-ink">
                        {locale === "id-ID" ? "Catatan tinjauan varians" : "Variance review note"}
                        <input type="text" maxLength={300} value={varianceNote} onChange={(event) => setVarianceNote(event.target.value)}
                          className="mt-1 min-h-9 w-full rounded-sm border border-control bg-surface px-3 text-sm text-ink" />
                      </label>
                      <button type="button" disabled={ackBusy} onClick={() => void handleAcknowledge(true)}
                        className="min-h-9 rounded-sm border border-hairline bg-surface px-3 text-xs font-semibold text-ink hover:bg-canvas disabled:opacity-50">
                        {ackBusy ? tr.close.ackBusy : locale === "id-ID" ? "Catat tinjauan" : "Record variance review"}
                      </button>
                    </div>
                  )}
                </section>
              )}

              {checklist && !checklist.canClose && (
                <p className="text-xs font-medium text-danger">{tr.close.cannotClose}</p>
              )}
            </section>
          )}

          <div className="flex flex-wrap items-center gap-2">
            <button
              type="submit"
              disabled={drawerBusy || (drawerAction === "close" && !checklist?.canClose)}
              className="min-h-9 rounded-sm bg-ink px-3.5 py-1.5 text-xs font-semibold text-canvas hover:bg-inkline disabled:opacity-50"
            >
              {drawerBusy
                ? tr.drawerBusy
                : drawerAction === "close"
                  ? tr.drawerSubmitClose
                  : drawerAction === "lock"
                    ? tr.drawerSubmitLock
                    : tr.drawerSubmitReopen}
            </button>
            <button
              type="button"
              onClick={() => {
                setDrawerAction(null);
                setDrawerPeriod(null);
              }}
              className="min-h-9 rounded-sm border border-hairline bg-surface px-3 py-1.5 text-xs font-medium text-ink hover:bg-canvas"
            >
              {tr.drawerCancel}
            </button>
          </div>
        </form>
      )}

      {/* S21: four-eyes reopen requests */}
      {overview && (
        <section id="reopen-requests" aria-labelledby="reopen-requests-heading" className="overflow-hidden rounded-md border border-hairline bg-surface">
          <div className="border-b border-hairline bg-canvas px-4 py-2.5">
            <h2 id="reopen-requests-heading" className="text-sm font-semibold text-ink">{tr.close.requestsTitle}</h2>
          </div>
          {reopenRequests.length === 0 ? (
            <p className="px-4 py-3 text-xs text-pebble">{tr.close.requestsEmpty}</p>
          ) : (
            <ul className="divide-y divide-hairline">
              {reopenRequests.map((r) => (
                <li key={r.requestId} data-reopen-request={r.targetPeriodCode} className="space-y-1.5 px-4 py-3 text-xs">
                  <div className="flex flex-wrap items-center justify-between gap-2">
                    <span className="font-semibold text-ink">
                      {tr.close[`kind_${r.kind}`] ?? r.kind} · <span className="font-code">{r.targetPeriodCode}</span>
                    </span>
                    <span className="font-semibold text-pebble">{tr.close[`reqStatus_${r.status}`] ?? r.status}</span>
                  </div>
                  <p className="text-ink">{r.reason}</p>
                  <p className="text-pebble">
                    {tr.close.requestedBy} {r.requestedByDisplayName} · {formatJakartaDateTime(r.requestedAtUtc, locale)}
                    {r.decidedByDisplayName && r.decidedAtUtc
                      ? ` — ${tr.close.decidedBy} ${r.decidedByDisplayName} · ${formatJakartaDateTime(r.decidedAtUtc, locale)}${r.decisionReason ? `: ${r.decisionReason}` : ""}`
                      : ""}
                  </p>
                  {r.status === "PENDING" && r.affectedPeriodCodes.length > 0 && (
                    <p className="text-pebble">
                      {tr.close.affected} <span className="font-code text-ink">{r.affectedPeriodCodes.join(", ")}</span>
                    </p>
                  )}
                  {r.canCancel && <p className="text-pebble">{tr.close.selfNotice}</p>}
                  {(r.canDecide || r.canCancel) && (
                    <div className="flex flex-wrap items-end gap-2 pt-1">
                      {r.canDecide && (
                        <label className="min-w-[220px] flex-1 font-medium text-ink">
                          {tr.close.decisionNoteLabel}
                          <input
                            type="text"
                            value={decisionNotes[r.requestId] ?? ""}
                            onChange={(e) => setDecisionNotes((prev) => ({ ...prev, [r.requestId]: e.target.value }))}
                            className="mt-1 min-h-9 w-full rounded-sm border border-control bg-surface px-3 text-sm text-ink"
                          />
                        </label>
                      )}
                      {r.canDecide && (
                        <>
                          <button
                            type="button"
                            disabled={requestBusyId === r.requestId}
                            onClick={() => void handleRequestAction(r, "APPROVED")}
                            className="min-h-9 rounded-sm bg-ink px-3 font-semibold text-canvas hover:bg-inkline disabled:opacity-50"
                          >
                            {tr.close.approve}
                          </button>
                          <button
                            type="button"
                            disabled={requestBusyId === r.requestId}
                            onClick={() => void handleRequestAction(r, "REJECTED")}
                            className="min-h-9 rounded-sm border border-hairline bg-surface px-3 font-semibold text-danger hover:bg-danger-wash disabled:opacity-50"
                          >
                            {tr.close.reject}
                          </button>
                        </>
                      )}
                      {r.canCancel && (
                        <button
                          type="button"
                          disabled={requestBusyId === r.requestId}
                          onClick={() => void handleRequestAction(r, "CANCEL")}
                          className="min-h-9 rounded-sm border border-hairline bg-surface px-3 font-medium text-ink hover:bg-canvas disabled:opacity-50"
                        >
                          {tr.close.cancel}
                        </button>
                      )}
                    </div>
                  )}
                </li>
              ))}
            </ul>
          )}
        </section>
      )}

      {/* TAB 1: Reconciliation & Period Close */}
      {overview && activeTab === "reconciliation-close" && (
        <div
          id="reports-panel-reconciliation-close"
          role="tabpanel"
          aria-labelledby="reports-tab-reconciliation-close"
          className="space-y-5"
        >
          {/* 5-Control Account Reconciliations */}
          <section className="overflow-hidden rounded-md border border-hairline bg-surface">
            <div className="border-b border-hairline bg-canvas px-4 py-3">
              <h2 className="text-sm font-semibold text-ink">
                {tr.reconciliationsTitle}
              </h2>
              <p className="mt-0.5 text-xs text-pebble">
                {tr.reconciliationsSubtitle}
              </p>
            </div>
            <div className="overflow-x-auto">
              <table className="w-full border-collapse text-left text-[13px]">
                <thead className="hidden border-b border-hairline bg-canvas text-xs font-semibold text-pebble lg:table-header-group">
                  <tr>
                    <th className="px-4 py-2.5 font-semibold">{tr.colControlAccount}</th>
                    <th className="px-3 py-2.5 text-right font-semibold whitespace-nowrap">{tr.colGlBalance}</th>
                    <th className="px-3 py-2.5 text-right font-semibold whitespace-nowrap">{tr.colSubledgerBalance}</th>
                    <th className="px-3 py-2.5 text-right font-semibold whitespace-nowrap">{tr.colVariance}</th>
                    <th className="px-3 py-2.5 text-right font-semibold whitespace-nowrap">{tr.colOpenItems}</th>
                    <th className="px-3 py-2.5 font-semibold whitespace-nowrap">{tr.colStatus}</th>
                    <th className="px-4 py-2.5 text-right font-semibold whitespace-nowrap">{tr.colDrilldown}</th>
                  </tr>
                </thead>
                <tbody className="divide-y divide-hairline">
                  {overview.reconciliations.map((row) => (
                    <tr
                      key={row.purposeCode}
                      className="block p-3.5 hover:bg-canvas/50 lg:table-row lg:p-0"
                    >
                      <td className="block pb-2 lg:table-cell lg:px-4 lg:py-2.5">
                        <div className="font-medium text-ink">{row.controlLabel}</div>
                        <div className="font-code text-xs text-pebble">
                          {row.accountCode ? `${row.accountCode} · ${row.accountName}` : "—"}
                        </div>
                      </td>
                      <td className="flex items-center justify-between py-1 lg:table-cell lg:px-3 lg:py-2.5 lg:text-right">
                        <span className="text-pebble lg:hidden">{tr.colGlBalance}</span>
                        <span className="font-code tabular-nums text-ink whitespace-nowrap">
                          {formatIdr(formatNumber(row.glBalance))}
                        </span>
                      </td>
                      <td className="flex items-center justify-between py-1 lg:table-cell lg:px-3 lg:py-2.5 lg:text-right">
                        <span className="text-pebble lg:hidden">{tr.colSubledgerBalance}</span>
                        <span className="font-code tabular-nums text-ink whitespace-nowrap">
                          {formatIdr(formatNumber(row.subledgerBalance))}
                        </span>
                      </td>
                      <td className="flex items-center justify-between py-1 lg:table-cell lg:px-3 lg:py-2.5 lg:text-right">
                        <span className="text-pebble lg:hidden">{tr.colVariance}</span>
                        <span className="font-code tabular-nums text-ink whitespace-nowrap">
                          {formatIdr(formatNumber(row.varianceAmount))}
                        </span>
                      </td>
                      <td className="flex items-center justify-between py-1 lg:table-cell lg:px-3 lg:py-2.5 lg:text-right">
                        <span className="text-pebble lg:hidden">{tr.colOpenItems}</span>
                        <span className="font-code tabular-nums text-pebble whitespace-nowrap">
                          {row.openItemCount}
                        </span>
                      </td>
                      <td className="flex items-center justify-between py-1 lg:table-cell lg:px-3 lg:py-2.5">
                        <span className="text-pebble lg:hidden">{tr.colStatus}</span>
                        <span
                          className={`inline-flex items-center gap-1.5 whitespace-nowrap rounded-full px-2.5 py-1 text-xs font-semibold ${
                            row.status === "RECONCILED"
                              ? "bg-ok-wash text-ok"
                              : "bg-warn-wash text-warn"
                          }`}
                        >
                          {row.status === "RECONCILED" ? (
                            <CheckCircle2 className="h-3.5 w-3.5 shrink-0" strokeWidth={1.75} aria-hidden="true" />
                          ) : (
                            <AlertCircle className="h-3.5 w-3.5 shrink-0" strokeWidth={1.75} aria-hidden="true" />
                          )}
                          {tr.reconciliationStatusLabels[row.status] ?? row.status}
                        </span>
                      </td>
                      <td className="block pt-2 lg:table-cell lg:px-4 lg:py-2.5 lg:text-right">
                        {row.accountId ? (
                          <button
                            type="button"
                            onClick={() => void openDrilldown(row.accountId!)}
                            className="inline-flex min-h-9 items-center gap-1.5 rounded-sm border border-hairline bg-surface px-2.5 py-1 text-xs font-medium text-cobalt-deep hover:bg-canvas whitespace-nowrap"
                          >
                            <FileSearch className="h-3.5 w-3.5" strokeWidth={1.75} aria-hidden="true" />
                            {tr.drilldownButton}
                          </button>
                        ) : (
                          <span className="text-pebble">—</span>
                        )}
                      </td>
                    </tr>
                  ))}
                </tbody>
              </table>
            </div>
          </section>

          {/* Financial Periods & Close Controls */}
          <section className="overflow-hidden rounded-md border border-hairline bg-surface">
            <div className="border-b border-hairline bg-canvas px-4 py-3">
              <h2 className="text-sm font-semibold text-ink">
                {tr.periodCloseTitle}
              </h2>
              <p className="mt-0.5 text-xs text-pebble">
                {tr.periodCloseSubtitle}
              </p>
            </div>
            <div className="overflow-x-auto">
              <table className="w-full border-collapse text-left text-[13px]">
                <thead className="hidden border-b border-hairline bg-canvas text-xs font-semibold text-pebble md:table-header-group">
                  <tr>
                    <th className="px-4 py-2.5 font-semibold whitespace-nowrap">{tr.colPeriodCode}</th>
                    <th className="px-3 py-2.5 font-semibold whitespace-nowrap">{tr.colDateRange}</th>
                    <th className="px-3 py-2.5 font-semibold whitespace-nowrap">{tr.colPeriodStatus}</th>
                    <th className="px-3 py-2.5 font-semibold">{tr.colCloseNote}</th>
                    {canAnyPeriodAction && (
                      <th className="px-4 py-2.5 text-right font-semibold whitespace-nowrap">{tr.colActions}</th>
                    )}
                  </tr>
                </thead>
                <tbody className="divide-y divide-hairline">
                  {overview.periods.map((period) => (
                    <tr
                      key={period.periodId}
                      className="block p-3.5 hover:bg-canvas/50 md:table-row md:p-0"
                    >
                      <td className="flex items-center justify-between py-1 md:table-cell md:px-4 md:py-2.5">
                        <span className="text-pebble md:hidden">{tr.colPeriodCode}</span>
                        <span className="font-code font-medium tabular-nums text-ink whitespace-nowrap">
                          {period.periodCode}
                        </span>
                      </td>
                      <td className="flex items-center justify-between py-1 md:table-cell md:px-3 md:py-2.5">
                        <span className="text-pebble md:hidden">{tr.colDateRange}</span>
                        <span className="font-code tabular-nums text-pebble whitespace-nowrap">
                          {period.startDate} – {period.endDate}
                        </span>
                      </td>
                      <td className="flex items-center justify-between py-1 md:table-cell md:px-3 md:py-2.5">
                        <span className="text-pebble md:hidden">{tr.colPeriodStatus}</span>
                        {renderPeriodStatusBadge(period.status)}
                      </td>
                      <td className="flex items-center justify-between gap-2 py-1 md:table-cell md:px-3 md:py-2.5">
                        <span className="text-pebble md:hidden">{tr.colCloseNote}</span>
                        <span className="text-right text-pebble md:text-left">
                          {period.closeNote || "—"}
                        </span>
                      </td>
                      {canAnyPeriodAction && (
                        <td className="block pt-2 md:table-cell md:px-4 md:py-2.5">
                          <div className="mt-1 flex flex-wrap items-center justify-start gap-1.5 md:mt-0 md:justify-end">
                            {period.status === "OPEN" && overview.canClosePeriod && (
                              <button
                                type="button"
                                onClick={() => openPeriodDrawer("close", period)}
                                className="inline-flex min-h-9 items-center gap-1 rounded-sm bg-ink px-3 py-1 text-xs font-semibold text-canvas hover:bg-inkline whitespace-nowrap"
                              >
                                {tr.closePeriodButton}
                              </button>
                            )}
                            {period.status === "CLOSED" && overview.canLockOrReopen && (
                              <>
                                <button
                                  type="button"
                                  onClick={() => openPeriodDrawer("reopen", period)}
                                  className="inline-flex min-h-9 items-center gap-1 rounded-sm border border-hairline bg-surface px-2.5 py-1 text-xs font-medium text-ink hover:bg-canvas whitespace-nowrap"
                                >
                                  <RotateCcw className="h-3.5 w-3.5" strokeWidth={1.75} aria-hidden="true" />
                                  {tr.reopenPeriodButton}
                                </button>
                                <button
                                  type="button"
                                  onClick={() => openPeriodDrawer("lock", period)}
                                  className="inline-flex min-h-9 items-center gap-1 whitespace-nowrap rounded-sm border border-hairline bg-surface px-3 text-xs font-medium text-danger hover:bg-danger-wash"
                                >
                                  <Lock className="h-3.5 w-3.5" strokeWidth={1.75} aria-hidden="true" />
                                  {tr.lockPeriodButton}
                                </button>
                              </>
                            )}
                            {period.status === "LOCKED" && (
                              <span className="inline-flex items-center gap-1 text-xs text-pebble whitespace-nowrap">
                                <Lock className="h-3.5 w-3.5" strokeWidth={1.75} aria-hidden="true" />
                                {tr.statusLabels.LOCKED}
                              </span>
                            )}
                          </div>
                        </td>
                      )}
                    </tr>
                  ))}
                </tbody>
              </table>
            </div>
          </section>

          {/* Period Close Audit History */}
          <section className="overflow-hidden rounded-md border border-hairline bg-surface">
            <div className="border-b border-hairline bg-canvas px-4 py-3">
              <h2 className="text-sm font-semibold text-ink">
                {tr.closeHistoryTitle}
              </h2>
            </div>
            {overview.closeReviews.length === 0 ? (
              <p className="px-4 py-5 text-xs text-pebble">
                {tr.closeHistoryEmpty}
              </p>
            ) : (
              <div className="overflow-x-auto">
                <table className="w-full border-collapse text-left text-[13px]">
                  <thead className="hidden border-b border-hairline bg-canvas text-xs font-semibold text-pebble lg:table-header-group">
                    <tr>
                      <th className="px-4 py-2.5 font-semibold whitespace-nowrap">{tr.colPeriodCode}</th>
                      <th className="px-3 py-2.5 font-semibold whitespace-nowrap">{tr.colReviewAction}</th>
                      <th className="px-3 py-2.5 text-right font-semibold whitespace-nowrap">{tr.colReviewTb}</th>
                      <th className="px-3 py-2.5 text-right font-semibold whitespace-nowrap">{tr.colReviewVariances}</th>
                      <th className="px-3 py-2.5 font-semibold">{tr.colReviewReason}</th>
                      <th className="px-4 py-2.5 text-right font-semibold whitespace-nowrap">{tr.colReviewTime}</th>
                    </tr>
                  </thead>
                  <tbody className="divide-y divide-hairline">
                    {overview.closeReviews.map((rev) => (
                      <tr key={rev.closeReviewId} className="block p-3.5 lg:table-row lg:p-0">
                        <td className="flex items-center justify-between py-1 lg:table-cell lg:px-4 lg:py-2.5">
                          <span className="text-pebble lg:hidden">{tr.colPeriodCode}</span>
                          <span className="font-code font-medium tabular-nums text-ink whitespace-nowrap">
                            {rev.periodCode}
                          </span>
                        </td>
                        <td className="flex items-center justify-between py-1 lg:table-cell lg:px-3 lg:py-2.5">
                          <span className="text-pebble lg:hidden">{tr.colReviewAction}</span>
                          <span className="font-medium text-ink whitespace-nowrap">
                            {tr.actionTypeLabels[rev.actionType] ?? rev.actionType}
                          </span>
                        </td>
                        <td className="flex items-center justify-between py-1 lg:table-cell lg:px-3 lg:py-2.5 lg:text-right">
                          <span className="text-pebble lg:hidden">{tr.colReviewTb}</span>
                          <span className="font-code tabular-nums text-ink whitespace-nowrap">
                            {formatIdr(formatNumber(rev.trialBalanceDebits))}
                          </span>
                        </td>
                        <td className="flex items-center justify-between py-1 lg:table-cell lg:px-3 lg:py-2.5 lg:text-right">
                          <span className="text-pebble lg:hidden">{tr.colReviewVariances}</span>
                          <span className="font-code tabular-nums text-pebble whitespace-nowrap">
                            {rev.reconciliationVarianceCount}
                          </span>
                        </td>
                        <td className="flex items-center justify-between gap-2 py-1 lg:table-cell lg:px-3 lg:py-2.5">
                          <span className="text-pebble lg:hidden">{tr.colReviewReason}</span>
                          <span className="text-right text-pebble lg:text-left">
                            {rev.reason || "—"}
                          </span>
                        </td>
                        <td className="flex items-center justify-between py-1 lg:table-cell lg:px-4 lg:py-2.5 lg:text-right">
                          <span className="text-pebble lg:hidden">{tr.colReviewTime}</span>
                          <span className="font-code tabular-nums text-pebble whitespace-nowrap">
                            {formatJakartaDateTime(rev.createdAtUtc, locale)}
                          </span>
                        </td>
                      </tr>
                    ))}
                  </tbody>
                </table>
              </div>
            )}
          </section>
        </div>
      )}

      {/* TAB 2: Trial Balance */}
      {overview && activeTab === "trial-balance" && (
        <section
          id="reports-panel-trial-balance"
          role="tabpanel"
          aria-labelledby="reports-tab-trial-balance"
          className="overflow-hidden rounded-md border border-hairline bg-surface"
        >
          <div className="border-b border-hairline bg-canvas px-4 py-3">
            <h2 className="text-sm font-semibold text-ink">
              {tr.tbTitle} · {overview.trialBalance.periodCode}
            </h2>
            <p className="mt-0.5 text-xs text-pebble">{tr.tbSubtitle}</p>
          </div>
          {overview.trialBalance.rows.length === 0 ? (
            <p className="px-4 py-5 text-xs text-pebble">{tr.tbEmpty}</p>
          ) : (
            <div className="overflow-x-auto">
              <table className="w-full border-collapse text-left text-[13px]">
                <thead className="border-b border-hairline bg-canvas text-xs font-semibold text-pebble">
                  <tr>
                    <th className="px-4 py-2.5 font-semibold">{tr.colAccount}</th>
                    <th className="px-3 py-2.5 font-semibold whitespace-nowrap">{tr.colType}</th>
                    <th className="px-3 py-2.5 text-right font-semibold whitespace-nowrap">{tr.colOpeningDr}</th>
                    <th className="px-3 py-2.5 text-right font-semibold whitespace-nowrap">{tr.colOpeningCr}</th>
                    <th className="px-3 py-2.5 text-right font-semibold whitespace-nowrap">{tr.colPeriodDr}</th>
                    <th className="px-3 py-2.5 text-right font-semibold whitespace-nowrap">{tr.colPeriodCr}</th>
                    <th className="px-3 py-2.5 text-right font-semibold whitespace-nowrap">{tr.colEndingDr}</th>
                    <th className="px-4 py-2.5 text-right font-semibold whitespace-nowrap">{tr.colEndingCr}</th>
                  </tr>
                </thead>
                <tbody className="divide-y divide-hairline">
                  {overview.trialBalance.rows.map((row) => (
                    <tr key={row.accountId} className="hover:bg-canvas/50">
                      <td className="px-4 py-2.5">
                        <button
                          type="button"
                          onClick={() => void openDrilldown(row.accountId)}
                          className="min-h-9 text-left font-medium text-cobalt-deep hover:underline"
                        >
                          <span className="font-code">{row.accountCode}</span> · {row.accountName}
                        </button>
                      </td>
                      <td className="px-3 py-2.5 text-pebble whitespace-nowrap">
                        {tr.accountTypeLabels[row.accountType] ?? row.accountType}
                      </td>
                      <td className="px-3 py-2.5 text-right font-code tabular-nums text-ink whitespace-nowrap">
                        {formatIdr(formatNumber(row.openingDebit))}
                      </td>
                      <td className="px-3 py-2.5 text-right font-code tabular-nums text-ink whitespace-nowrap">
                        {formatIdr(formatNumber(row.openingCredit))}
                      </td>
                      <td className="px-3 py-2.5 text-right font-code tabular-nums text-ink whitespace-nowrap">
                        {formatIdr(formatNumber(row.periodDebit))}
                      </td>
                      <td className="px-3 py-2.5 text-right font-code tabular-nums text-ink whitespace-nowrap">
                        {formatIdr(formatNumber(row.periodCredit))}
                      </td>
                      <td className="px-3 py-2.5 text-right font-code tabular-nums text-ink whitespace-nowrap">
                        {formatIdr(formatNumber(row.endingDebit))}
                      </td>
                      <td className="px-4 py-2.5 text-right font-code tabular-nums text-ink whitespace-nowrap">
                        {formatIdr(formatNumber(row.endingCredit))}
                      </td>
                    </tr>
                  ))}
                </tbody>
                <tfoot className="border-t-2 border-hairline bg-canvas font-semibold">
                  <tr>
                    <td colSpan={2} className="px-4 py-2.5 text-ink">
                      {tr.tbTotalLabel}
                    </td>
                    <td className="px-3 py-2.5 text-right font-code tabular-nums text-ink whitespace-nowrap">
                      {formatIdr(formatNumber(overview.trialBalance.totalOpeningDebit))}
                    </td>
                    <td className="px-3 py-2.5 text-right font-code tabular-nums text-ink whitespace-nowrap">
                      {formatIdr(formatNumber(overview.trialBalance.totalOpeningCredit))}
                    </td>
                    <td className="px-3 py-2.5 text-right font-code tabular-nums text-ink whitespace-nowrap">
                      {formatIdr(formatNumber(overview.trialBalance.totalPeriodDebit))}
                    </td>
                    <td className="px-3 py-2.5 text-right font-code tabular-nums text-ink whitespace-nowrap">
                      {formatIdr(formatNumber(overview.trialBalance.totalPeriodCredit))}
                    </td>
                    <td className="px-3 py-2.5 text-right font-code tabular-nums text-ink whitespace-nowrap">
                      {formatIdr(formatNumber(overview.trialBalance.totalEndingDebit))}
                    </td>
                    <td className="px-4 py-2.5 text-right font-code tabular-nums text-ink whitespace-nowrap">
                      {formatIdr(formatNumber(overview.trialBalance.totalEndingCredit))}
                    </td>
                  </tr>
                </tfoot>
              </table>
            </div>
          )}
        </section>
      )}

      {/* TAB 3: Profit & Loss and Balance Sheet */}
      {overview && activeTab === "statements" && (
        <div
          id="reports-panel-statements"
          role="tabpanel"
          aria-labelledby="reports-tab-statements"
          className="grid grid-cols-1 gap-4 lg:grid-cols-2"
        >
          {/* P&L */}
          <section className="overflow-hidden rounded-md border border-hairline bg-surface">
            <div className="border-b border-hairline bg-canvas px-4 py-3">
              <h2 className="text-sm font-semibold text-ink">{tr.pnlTitle}</h2>
              <p className="mt-0.5 font-code text-xs tabular-nums text-pebble">
                {tr.range.rangeCaption}: {overview.trialBalance.periodCode}
              </p>
            </div>
            <div className="space-y-4 p-4 text-xs">
              <div>
                <h3 className="mb-1.5 font-semibold text-pebble">
                  {tr.pnlRevenueHeading}
                </h3>
                <div className="divide-y divide-hairline">
                  {overview.profitAndLoss.revenueLines.map((line) => (
                    <div key={line.accountId} className="flex items-center justify-between gap-2 py-1.5">
                      <button
                        type="button"
                        onClick={() => void openDrilldown(line.accountId)}
                        className="min-h-9 text-left text-cobalt-deep hover:underline"
                      >
                        <span className="font-code">{line.accountCode}</span> · {line.accountName}
                      </button>
                      <span className="font-code tabular-nums text-ink whitespace-nowrap">
                        {formatIdr(formatNumber(line.amount))}
                      </span>
                    </div>
                  ))}
                  <div className="flex items-center justify-between gap-2 pt-2 font-semibold text-ink">
                    <span>{tr.pnlTotalRevenue}</span>
                    <span className="font-code tabular-nums whitespace-nowrap">
                      {formatIdr(formatNumber(overview.profitAndLoss.totalRevenue))}
                    </span>
                  </div>
                </div>
              </div>

              <div>
                <h3 className="mb-1.5 font-semibold text-pebble">
                  {tr.pnlExpenseHeading}
                </h3>
                <div className="divide-y divide-hairline">
                  {overview.profitAndLoss.expenseLines.map((line) => (
                    <div key={line.accountId} className="flex items-center justify-between gap-2 py-1.5">
                      <button
                        type="button"
                        onClick={() => void openDrilldown(line.accountId)}
                        className="min-h-9 text-left text-cobalt-deep hover:underline"
                      >
                        <span className="font-code">{line.accountCode}</span> · {line.accountName}
                      </button>
                      <span className="font-code tabular-nums text-ink whitespace-nowrap">
                        {formatIdr(formatNumber(line.amount))}
                      </span>
                    </div>
                  ))}
                  <div className="flex items-center justify-between gap-2 pt-2 font-semibold text-ink">
                    <span>{tr.pnlTotalExpense}</span>
                    <span className="font-code tabular-nums whitespace-nowrap">
                      {formatIdr(formatNumber(overview.profitAndLoss.totalExpense))}
                    </span>
                  </div>
                </div>
              </div>

              <div className="flex items-center justify-between gap-2 border-t-2 border-hairline pt-3 text-sm font-semibold text-ink">
                <span>{tr.pnlNetIncome}</span>
                <span className="font-code tabular-nums whitespace-nowrap">
                  {formatIdr(formatNumber(overview.profitAndLoss.netIncome))}
                </span>
              </div>

              {overview.dimensionBreakdown && overview.dimensionBreakdown.length > 0 && (
                <div className="border-t border-hairline pt-3">
                  <h3 className="mb-2 font-semibold text-pebble">
                    {locale === "id-ID" ? "Ringkasan Laba Rugi per Dimensi" : "P&L Breakdown by Dimension"} ({overview.groupByDimension})
                  </h3>
                  <div className="overflow-x-auto">
                    <table className="w-full text-xs tabular-nums">
                      <thead>
                        <tr className="border-b border-hairline text-pebble">
                          <th className="py-1.5 text-left">{locale === "id-ID" ? "Dimensi" : "Dimension"}</th>
                          <th className="py-1.5 text-right">{tr.pnlRevenueHeading}</th>
                          <th className="py-1.5 text-right">{tr.pnlExpenseHeading}</th>
                          <th className="py-1.5 text-right">{tr.pnlNetIncome}</th>
                        </tr>
                      </thead>
                      <tbody className="divide-y divide-hairline">
                        {overview.dimensionBreakdown.map((row) => (
                          <tr key={row.dimensionValueId ?? row.code}>
                            <td className="py-1.5"><span className="font-code">{row.code}</span> · {row.name}</td>
                            <td className="py-1.5 text-right font-code">{formatIdr(formatNumber(row.totalRevenue))}</td>
                            <td className="py-1.5 text-right font-code">{formatIdr(formatNumber(row.totalExpense))}</td>
                            <td className="py-1.5 text-right font-code font-semibold">{formatIdr(formatNumber(row.netIncome))}</td>
                          </tr>
                        ))}
                      </tbody>
                    </table>
                  </div>
                </div>
              )}
            </div>
          </section>

          {/* Balance Sheet */}
          <section className="overflow-hidden rounded-md border border-hairline bg-surface">
            <div className="flex items-center justify-between gap-2 border-b border-hairline bg-canvas px-4 py-3">
              <h2 className="text-sm font-semibold text-ink">{tr.bsTitle}</h2>
              <span
                className={`inline-flex items-center gap-1.5 whitespace-nowrap rounded-full px-2.5 py-1 text-xs font-semibold ${
                  overview.balanceSheet.isBalanced
                    ? "bg-ok-wash text-ok"
                    : "bg-danger-wash text-danger"
                }`}
              >
                {overview.balanceSheet.isBalanced ? (
                  <CheckCircle2 className="h-3.5 w-3.5 shrink-0" strokeWidth={1.75} aria-hidden="true" />
                ) : (
                  <AlertCircle className="h-3.5 w-3.5 shrink-0" strokeWidth={1.75} aria-hidden="true" />
                )}
                {overview.balanceSheet.isBalanced ? tr.bsBalancedBadge : tr.bsUnbalancedBadge}
              </span>
            </div>
            <div className="space-y-4 p-4 text-xs">
              <div>
                <h3 className="mb-1.5 font-semibold text-pebble">
                  {tr.bsAssetHeading}
                </h3>
                <div className="divide-y divide-hairline">
                  {overview.balanceSheet.assetLines.map((line) => (
                    <div key={line.accountId} className="flex items-center justify-between gap-2 py-1.5">
                      <button
                        type="button"
                        onClick={() => void openDrilldown(line.accountId)}
                        className="min-h-9 text-left text-cobalt-deep hover:underline"
                      >
                        <span className="font-code">{line.accountCode}</span> · {line.accountName}
                      </button>
                      <span className="font-code tabular-nums text-ink whitespace-nowrap">
                        {formatIdr(formatNumber(line.amount))}
                      </span>
                    </div>
                  ))}
                  <div className="flex items-center justify-between gap-2 pt-2 font-semibold text-ink">
                    <span>{tr.bsTotalAssets}</span>
                    <span className="font-code tabular-nums whitespace-nowrap">
                      {formatIdr(formatNumber(overview.balanceSheet.totalAssets))}
                    </span>
                  </div>
                </div>
              </div>

              <div>
                <h3 className="mb-1.5 font-semibold text-pebble">
                  {tr.bsLiabilityHeading} &amp; {tr.bsEquityHeading}
                </h3>
                <div className="divide-y divide-hairline">
                  {overview.balanceSheet.liabilityLines.map((line) => (
                    <div key={line.accountId} className="flex items-center justify-between gap-2 py-1.5">
                      <button
                        type="button"
                        onClick={() => void openDrilldown(line.accountId)}
                        className="min-h-9 text-left text-cobalt-deep hover:underline"
                      >
                        <span className="font-code">{line.accountCode}</span> · {line.accountName}
                      </button>
                      <span className="font-code tabular-nums text-ink whitespace-nowrap">
                        {formatIdr(formatNumber(line.amount))}
                      </span>
                    </div>
                  ))}
                  {overview.balanceSheet.equityLines.map((line) => (
                    <div key={line.accountId} className="flex items-center justify-between gap-2 py-1.5">
                      <button
                        type="button"
                        onClick={() => void openDrilldown(line.accountId)}
                        className="min-h-9 text-left text-cobalt-deep hover:underline"
                      >
                        <span className="font-code">{line.accountCode}</span> · {line.accountName}
                      </button>
                      <span className="font-code tabular-nums text-ink whitespace-nowrap">
                        {formatIdr(formatNumber(line.amount))}
                      </span>
                    </div>
                  ))}
                  {formatNumber(overview.balanceSheet.priorYearsUnclosedEarnings) !== 0 && (
                    <div className="flex items-center justify-between gap-2 py-2 text-pebble">
                      <span>{tr.range.priorUnclosed}</span>
                      <span className="font-code tabular-nums text-ink whitespace-nowrap">
                        {formatIdr(formatNumber(overview.balanceSheet.priorYearsUnclosedEarnings))}
                      </span>
                    </div>
                  )}
                  <div className="flex items-center justify-between gap-2 py-2 text-pebble">
                    <span>{tr.bsCurrentEarnings}</span>
                    <span className="font-code tabular-nums text-ink whitespace-nowrap">
                      {formatIdr(formatNumber(overview.balanceSheet.currentEarnings))}
                    </span>
                  </div>
                  <div className="flex items-center justify-between gap-2 pt-2 font-semibold text-ink">
                    <span>{tr.bsTotalLiabEquity}</span>
                    <span className="font-code tabular-nums whitespace-nowrap">
                      {formatIdr(formatNumber(overview.balanceSheet.totalLiabilitiesAndEquity))}
                    </span>
                  </div>
                </div>
              </div>
            </div>
          </section>

          {/* Cash flow (indirect) */}
          <section id="reports-cash-flow" className="overflow-hidden rounded-md border border-hairline bg-surface lg:col-span-2">
            <div className="flex flex-wrap items-center justify-between gap-2 border-b border-hairline bg-canvas px-4 py-3">
              <div>
                <h2 className="text-sm font-semibold text-ink">{tr.range.cashFlowTitle}</h2>
                <p className="mt-0.5 font-code text-xs tabular-nums text-pebble">
                  {tr.range.rangeCaption}: {overview.trialBalance.periodCode}
                </p>
              </div>
              <span
                className={`inline-flex items-center gap-1.5 whitespace-nowrap rounded-full px-2.5 py-1 text-xs font-semibold ${
                  overview.cashFlow.isReconciled ? "bg-ok-wash text-ok" : "bg-danger-wash text-danger"
                }`}
              >
                {overview.cashFlow.isReconciled ? (
                  <CheckCircle2 className="h-3.5 w-3.5 shrink-0" strokeWidth={1.75} aria-hidden="true" />
                ) : (
                  <AlertCircle className="h-3.5 w-3.5 shrink-0" strokeWidth={1.75} aria-hidden="true" />
                )}
                {overview.cashFlow.isReconciled ? tr.range.cashFlowReconciled : tr.range.cashFlowNotReconciled}
              </span>
            </div>
            <div className="divide-y divide-hairline p-4 text-xs">
              <div className="flex items-center justify-between gap-2 py-1.5 text-ink">
                <span>{tr.range.cashFlowNetIncome}</span>
                <span className="font-code tabular-nums whitespace-nowrap">{formatIdr(formatNumber(overview.cashFlow.netIncome))}</span>
              </div>
              <div className="py-1.5">
                <p className="font-semibold text-pebble">{tr.range.cashFlowOperating}</p>
                {overview.cashFlow.operatingLines.length === 0 ? (
                  <p className="py-1 text-pebble">{tr.range.cashFlowNoLines}</p>
                ) : (
                  overview.cashFlow.operatingLines.map((line) => (
                    <div key={line.accountId} className="flex items-center justify-between gap-2 py-1 pl-3">
                      <span>
                        <span className="font-code">{line.accountCode}</span> · {line.accountName}
                      </span>
                      <span className="font-code tabular-nums text-ink whitespace-nowrap">{formatIdr(formatNumber(line.amount))}</span>
                    </div>
                  ))
                )}
              </div>
              <div className="flex items-center justify-between gap-2 py-1.5 font-semibold text-ink">
                <span>{tr.range.cashFlowOperatingTotal}</span>
                <span className="font-code tabular-nums whitespace-nowrap">
                  {formatIdr(formatNumber(overview.cashFlow.netIncome) + formatNumber(overview.cashFlow.operatingActivities))}
                </span>
              </div>
              <div className="flex items-center justify-between gap-2 py-1.5 font-semibold text-ink">
                <span>
                  {tr.range.cashFlowInvesting}
                  <span className="block font-normal text-pebble">{tr.range.cashFlowInvestingNote}</span>
                </span>
                <span className="font-code tabular-nums whitespace-nowrap">
                  {formatIdr(formatNumber(overview.cashFlow.investingActivities))}
                </span>
              </div>
              <div className="py-1.5">
                <div className="flex items-center justify-between gap-2 font-semibold text-ink">
                  <span>{tr.range.cashFlowFinancing}</span>
                  <span className="font-code tabular-nums whitespace-nowrap">
                    {formatIdr(formatNumber(overview.cashFlow.financingActivities))}
                  </span>
                </div>
                {overview.cashFlow.financingLines.map((line) => (
                  <div key={line.accountId} className="flex items-center justify-between gap-2 py-1 pl-3">
                    <span>
                      <span className="font-code">{line.accountCode}</span> · {line.accountName}
                    </span>
                    <span className="font-code tabular-nums text-ink whitespace-nowrap">{formatIdr(formatNumber(line.amount))}</span>
                  </div>
                ))}
              </div>
              <div className="flex items-center justify-between gap-2 border-t-2 border-hairline pt-3 text-sm font-semibold text-ink">
                <span>{tr.range.cashFlowNetChange}</span>
                <span className="font-code tabular-nums whitespace-nowrap">{formatIdr(formatNumber(overview.cashFlow.netChangeInCash))}</span>
              </div>
              <div className="flex items-center justify-between gap-2 py-1.5 text-pebble">
                <span>{tr.range.cashFlowOpening}</span>
                <span className="font-code tabular-nums text-ink whitespace-nowrap">{formatIdr(formatNumber(overview.cashFlow.openingCash))}</span>
              </div>
              <div className="flex items-center justify-between gap-2 py-1.5 font-semibold text-ink">
                <span>{tr.range.cashFlowClosing}</span>
                <span className="font-code tabular-nums whitespace-nowrap">{formatIdr(formatNumber(overview.cashFlow.closingCash))}</span>
              </div>
            </div>
          </section>
        </div>
      )}

      {/* TAB 4: AP & AR Aging Summary */}
      {overview && activeTab === "aging" && (
        <section
          id="reports-panel-aging"
          role="tabpanel"
          aria-labelledby="reports-tab-aging"
          className="space-y-3"
        >
          <div>
            <h2 className="text-sm font-semibold text-ink">{tr.agingTitle}</h2>
            <p className="text-xs text-pebble">{tr.agingSubtitle}</p>
          </div>
          <div className="grid grid-cols-1 gap-4 lg:grid-cols-2">
            {renderAgingCard(tr.agingApHeading, overview.apAging)}
            {renderAgingCard(tr.agingArHeading, overview.arAging)}
          </div>
        </section>
      )}

      {/* Source-Linked GL Account Ledger Drilldown Panel */}
      {drilldownAccountId && (
        <section
          aria-label={tr.drilldownTitle}
          className="overflow-hidden rounded-md border border-hairline bg-surface"
        >
          <div className="flex flex-wrap items-center justify-between gap-2 border-b border-hairline bg-canvas px-4 py-3">
            <div>
              <h2 className="text-sm font-semibold text-ink">
                {tr.drilldownTitle}
                {drilldownData ? ` · ${drilldownData.accountCode} ${drilldownData.accountName}` : ""}
              </h2>
            </div>
            <button
              type="button"
              onClick={() => {
                setDrilldownAccountId(null);
                setDrilldownData(null);
              }}
              className="inline-flex min-h-9 items-center gap-1 rounded-sm border border-hairline bg-surface px-3 py-1 text-xs font-medium text-ink hover:bg-canvas"
            >
              <X className="h-3.5 w-3.5" strokeWidth={1.75} aria-hidden="true" />
              {tr.drilldownCloseButton}
            </button>
          </div>

          {drilldownLoading ? (
            <p className="px-4 py-5 text-xs text-pebble">{tr.drilldownLoading}</p>
          ) : !drilldownData || drilldownData.entries.length === 0 ? (
            <p className="px-4 py-5 text-xs text-pebble">{tr.drilldownEmpty}</p>
          ) : (
            <div className="overflow-x-auto">
              <table className="w-full border-collapse text-left text-[13px]">
                <thead className="border-b border-hairline bg-canvas text-xs font-semibold text-pebble">
                  <tr>
                    <th className="px-4 py-2.5 font-semibold whitespace-nowrap">{tr.colJournalNumber}</th>
                    <th className="px-3 py-2.5 font-semibold whitespace-nowrap">{tr.colPostingDate}</th>
                    <th className="px-3 py-2.5 font-semibold whitespace-nowrap">{tr.colSource}</th>
                    <th className="px-3 py-2.5 font-semibold">{tr.colDescription}</th>
                    <th className="px-3 py-2.5 text-right font-semibold whitespace-nowrap">{tr.colDebit}</th>
                    <th className="px-3 py-2.5 text-right font-semibold whitespace-nowrap">{tr.colCredit}</th>
                    <th className="px-4 py-2.5 text-right font-semibold whitespace-nowrap">{tr.colRunningBalance}</th>
                  </tr>
                </thead>
                <tbody className="divide-y divide-hairline">
                  {drilldownData.entries.map((entry) => (
                    <tr key={`${entry.journalId}-${entry.debitAmount}-${entry.creditAmount}`}>
                      <td className="px-4 py-2 font-code font-medium tabular-nums text-ink whitespace-nowrap">
                        {entry.journalNumber}
                      </td>
                      <td className="px-3 py-2 font-code tabular-nums text-pebble whitespace-nowrap">
                        {entry.postingDate}
                      </td>
                      <td className="px-3 py-2 text-pebble whitespace-nowrap">
                        {formatSourceLabel(entry.sourceModule, entry.sourceDocumentType)}
                      </td>
                      <td className="px-3 py-2 text-ink">{entry.description}</td>
                      <td className="px-3 py-2 text-right font-code tabular-nums text-ink whitespace-nowrap">
                        {formatIdr(formatNumber(entry.debitAmount))}
                      </td>
                      <td className="px-3 py-2 text-right font-code tabular-nums text-ink whitespace-nowrap">
                        {formatIdr(formatNumber(entry.creditAmount))}
                      </td>
                      <td className="px-4 py-2 text-right font-code tabular-nums font-medium text-ink whitespace-nowrap">
                        {formatIdr(formatNumber(entry.runningBalance))}
                      </td>
                    </tr>
                  ))}
                </tbody>
              </table>
            </div>
          )}
        </section>
      )}
      {tenantId && entityId && (
        <BudgetVsActualPanel tenantId={tenantId} entityId={entityId} departmentId={selectedDepartmentId || undefined} />
      )}
      {tenantId && entityId && (
        <FxRevaluationPanel
          tenantId={tenantId}
          entityId={entityId}
          periodId={selectedPeriodId || overview?.trialBalance.periodId || undefined}
          canRun={Boolean(overview?.canClosePeriod)}
        />
      )}
    </div>
  );
}
