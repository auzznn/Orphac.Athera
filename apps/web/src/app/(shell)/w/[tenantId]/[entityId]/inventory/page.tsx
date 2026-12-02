"use client";

import React, { useCallback, useEffect, useRef, useState } from "react";
import { LandedCostPanel } from "@/components/inventory/LandedCostPanel";
import { InventoryOperationsPanel } from "@/components/InventoryOperationsPanel";
import Link from "next/link";
import { useParams, useRouter } from "next/navigation";
import {
  AlertCircle,
  ArrowLeft,
  ArrowRightLeft,
  Building2,
  CheckCircle2,
  ClipboardCheck,
  Clock,
  Eye,
  FileSpreadsheet,
  Package,
  RefreshCw,
  ShieldCheck,
} from "lucide-react";
import {
  ApiProblemError,
  createWarehouse,
  createWarehouseLocation,
  EntityWorkspaceDetailResponse,
  fetchEntityWorkspaceDetail,
  fetchInventoryOverview,
  fetchItemValuationLedger,
  getItemStockDetail,
  InventoryOverviewResponse,
  ItemStockDetailResponse,
  ItemValuationLedgerResponse,
  listInventoryWarehouses,
  WarehouseDto,
} from "@/lib/api/client";
import {
  InspectionStatusBadge,
  InventoryStockDetailSheet,
} from "@/components/inventory/InventoryStockDetailSheet";
import { formatIdr, formatUnitCostIdr, formatJakartaDateTime } from "@/lib/i18n/messages";
import { useLocale } from "@/lib/i18n/LocaleProvider";
import { formatQuantityValue, formatSignedQuantityValue, parseScaledBigInt } from "@/lib/receivingMath";

const WAREHOUSE_ZONE_TYPES = ["STORAGE", "QUARANTINE", "BLOCKED_HOLD", "DISPATCH", "RECEIVING_STAGING"] as const;

async function fetchItemLedgerAndDetail(
  tenantId: string,
  entityId: string,
  itemId: string,
): Promise<{ ledger: ItemValuationLedgerResponse; stockDetail: ItemStockDetailResponse | null }> {
  const [ledger, stockDetail] = await Promise.all([
    fetchItemValuationLedger(tenantId, entityId, itemId),
    Promise.resolve(
      typeof getItemStockDetail === "function" ? getItemStockDetail(tenantId, entityId, itemId) : null,
    ).catch(() => null),
  ]);
  return { ledger, stockDetail };
}

function PoolStatusBadge({ status, label }: { status: string; label: string }) {
  if (status === "ACTIVE") {
    return (
      <span className="inline-flex items-center gap-1.5 whitespace-nowrap rounded-full bg-ok-wash px-2.5 py-1 text-xs font-semibold text-ok">
        <CheckCircle2 className="h-3.5 w-3.5 shrink-0" strokeWidth={1.75} aria-hidden="true" />
        <span>{label}</span>
      </span>
    );
  }
  return (
    <span className="inline-flex items-center gap-1.5 whitespace-nowrap rounded-full bg-danger-wash px-2.5 py-1 text-xs font-semibold text-danger">
      <AlertCircle className="h-3.5 w-3.5 shrink-0" strokeWidth={1.75} aria-hidden="true" />
      <span>{label}</span>
    </span>
  );
}

function AccrualStatusBadge({ status, label }: { status: string; label: string }) {
  if (status === "CLEARED") {
    return (
      <span className="inline-flex items-center gap-1.5 whitespace-nowrap rounded-full bg-ok-wash px-2.5 py-1 text-xs font-semibold text-ok">
        <CheckCircle2 className="h-3.5 w-3.5 shrink-0" strokeWidth={1.75} aria-hidden="true" />
        <span>{label}</span>
      </span>
    );
  }
  return (
    <span className="inline-flex items-center gap-1.5 whitespace-nowrap rounded-full bg-warn-wash px-2.5 py-1 text-xs font-semibold text-warn">
      <Clock className="h-3.5 w-3.5 shrink-0" strokeWidth={1.75} aria-hidden="true" />
      <span>{label}</span>
    </span>
  );
}

function InventoryErrorCard({
  problem,
  onRetry,
}: {
  problem: ApiProblemError;
  onRetry: () => void;
}) {
  const { t } = useLocale();
  const isForbidden = problem.status === 403;
  const isNotFound = problem.status === 404;

  const title = isForbidden
    ? t.entitySheet.forbiddenTitle
    : isNotFound
      ? t.entitySheet.unavailableTitle
      : t.inventory.loadErrorTitle;
  const body = isForbidden
    ? t.entitySheet.forbiddenBody
    : isNotFound
      ? t.entitySheet.unavailableBody
      : problem.detail;

  return (
    <div
      role="alert"
      className="mx-auto max-w-2xl rounded-md border border-hairline bg-surface p-6"
    >
      <div className="flex items-start gap-3">
        <AlertCircle
          className="mt-0.5 h-5 w-5 shrink-0 text-danger"
          strokeWidth={1.75}
          aria-hidden="true"
        />
        <div className="space-y-2">
          <h1 className="text-base font-semibold text-ink">{title}</h1>
          <p className="text-sm text-pebble">{body}</p>
          <div className="flex flex-wrap gap-2 pt-2">
            {!isForbidden && !isNotFound ? (
              <button
                type="button"
                onClick={onRetry}
                className="inline-flex min-h-10 items-center gap-1.5 rounded-sm bg-ink px-4 text-xs font-semibold text-canvas hover:bg-inkline"
              >
                <RefreshCw className="h-3.5 w-3.5" strokeWidth={1.75} aria-hidden="true" />
                <span>{t.inventory.retryButton}</span>
              </button>
            ) : null}
            <Link
              href="/workspaces"
              className="inline-flex min-h-10 items-center rounded-sm border border-hairline bg-surface px-4 text-xs font-semibold text-ink hover:bg-canvas"
            >
              {t.entitySheet.returnWorkspaces}
            </Link>
          </div>
        </div>
      </div>
    </div>
  );
}

export function InventorySheet({ tenantId, entityId }: { tenantId: string; entityId: string }) {
  const router = useRouter();
  const routerRef = useRef(router);
  const detailReqSeqRef = useRef(0);
  const { locale, t } = useLocale();

  const [workspace, setWorkspace] = useState<EntityWorkspaceDetailResponse | null>(null);
  const [overview, setOverview] = useState<InventoryOverviewResponse | null>(null);
  const [problem, setProblem] = useState<ApiProblemError | null>(null);
  const [loading, setLoading] = useState(true);
  const [retryNonce, setRetryNonce] = useState(0);

  const [activeTab, setActiveTab] = useState<"positions" | "inspections" | "accruals" | "movements">("positions");
  const [searchFilter, setSearchFilter] = useState("");
  const [statusFilter, setStatusFilter] = useState("");
  const [refreshing, setRefreshing] = useState(false);

  const [selectedItemId, setSelectedItemId] = useState<string | null>(null);
  const [ledgerData, setLedgerData] = useState<ItemValuationLedgerResponse | null>(null);
  const [ledgerLoading, setLedgerLoading] = useState(false);
  const [stockDetail, setStockDetail] = useState<ItemStockDetailResponse | null>(null);
  const [stockDetailLoading, setStockDetailLoading] = useState(false);

  const [warehouses, setWarehouses] = useState<WarehouseDto[]>([]);
  const [whPanelOpen, setWhPanelOpen] = useState(false);
  const [whCode, setWhCode] = useState("");
  const [whName, setWhName] = useState("");
  const [locWhId, setLocWhId] = useState("");
  const [locCode, setLocCode] = useState("");
  const [locName, setLocName] = useState("");
  const [locZone, setLocZone] = useState("STORAGE");
  const [locDefault, setLocDefault] = useState(false);
  const [whBusy, setWhBusy] = useState(false);
  const [whFeedback, setWhFeedback] = useState<{ kind: "warehouse" | "location"; code: string } | null>(null);
  const [whError, setWhError] = useState<{ errorCode?: string; fallback?: string } | null>(null);

  useEffect(() => {
    routerRef.current = router;
  }, [router]);

  useEffect(() => {
    let active = true;

    Promise.all([
      fetchEntityWorkspaceDetail(tenantId, entityId),
      fetchInventoryOverview(tenantId, entityId),
      Promise.resolve(
        typeof listInventoryWarehouses === "function" ? listInventoryWarehouses(tenantId, entityId) : null,
      ).catch(() => null),
    ])
      .then(([ws, ov, whData]) => {
        if (!active) return;
        setWorkspace(ws);
        setOverview(ov);
        if (whData?.warehouses) {
          setWarehouses(whData.warehouses);
          if (whData.warehouses[0]) setLocWhId(whData.warehouses[0].warehouseId);
        }
        setProblem(null);
        setLoading(false);

        const firstItem = ov.positions[0]?.itemId ?? null;
        if (firstItem) {
          const reqSeq = ++detailReqSeqRef.current;
          setSelectedItemId(firstItem);
          setLedgerLoading(true);
          setStockDetailLoading(true);
          fetchItemLedgerAndDetail(tenantId, entityId, firstItem)
            .then(({ ledger, stockDetail: nextStockDetail }) => {
              if (!active || detailReqSeqRef.current !== reqSeq) return;
              setLedgerData(ledger);
              setStockDetail(nextStockDetail);
            })
            .catch(() => {
              // Non-fatal detail fetch; user can retry on item click.
            })
            .finally(() => {
              if (active && detailReqSeqRef.current === reqSeq) {
                setLedgerLoading(false);
                setStockDetailLoading(false);
              }
            });
        }
      })
      .catch((err) => {
        if (!active) return;
        const apiProblem = err as ApiProblemError;
        if (apiProblem.status === 401) {
          routerRef.current.replace("/login");
          return;
        }
        setProblem(apiProblem);
        setLoading(false);
      });

    return () => {
      active = false;
    };
  }, [tenantId, entityId, retryNonce]);

  const handleRefresh = useCallback(
    async (opts?: { search?: string; stockStatus?: string }) => {
      setRefreshing(true);
      try {
        const s = opts?.search !== undefined ? opts.search : searchFilter;
        const st = opts?.stockStatus !== undefined ? opts.stockStatus : statusFilter;
        const [nextOv, whData] = await Promise.all([
          fetchInventoryOverview(tenantId, entityId, {
            search: s || undefined,
            stockStatus: st || undefined,
          }),
          Promise.resolve(
            typeof listInventoryWarehouses === "function" ? listInventoryWarehouses(tenantId, entityId) : null,
          ).catch(() => null),
        ]);
        setOverview(nextOv);
        if (whData?.warehouses) {
          setWarehouses(whData.warehouses);
          if (!locWhId && whData.warehouses[0]) setLocWhId(whData.warehouses[0].warehouseId);
        }
        const targetItem =
          selectedItemId && nextOv.positions.some((p) => p.itemId === selectedItemId)
            ? selectedItemId
            : nextOv.positions[0]?.itemId ?? null;
        setSelectedItemId(targetItem);
        if (targetItem) {
          const reqSeq = ++detailReqSeqRef.current;
          const { ledger, stockDetail: nextStockDetail } = await fetchItemLedgerAndDetail(
            tenantId,
            entityId,
            targetItem,
          );
          if (detailReqSeqRef.current === reqSeq) {
            setLedgerData(ledger);
            setStockDetail(nextStockDetail);
            setLedgerLoading(false);
            setStockDetailLoading(false);
          }
        } else {
          detailReqSeqRef.current++;
          setLedgerData(null);
          setStockDetail(null);
          setLedgerLoading(false);
          setStockDetailLoading(false);
        }
      } catch (err) {
        const apiErr = err as ApiProblemError;
        if (apiErr.status === 401) {
          routerRef.current.replace("/login");
          return;
        }
        setProblem(apiErr);
      } finally {
        setRefreshing(false);
      }
    },
    [tenantId, entityId, searchFilter, statusFilter, selectedItemId, locWhId],
  );

  const handleInspectItem = async (itemId: string) => {
    const reqSeq = ++detailReqSeqRef.current;
    setSelectedItemId(itemId);
    setLedgerLoading(true);
    setStockDetailLoading(true);
    try {
      const { ledger, stockDetail: nextStockDetail } = await fetchItemLedgerAndDetail(
        tenantId,
        entityId,
        itemId,
      );
      if (detailReqSeqRef.current === reqSeq) {
        setLedgerData(ledger);
        setStockDetail(nextStockDetail);
      }
    } catch (err) {
      if (detailReqSeqRef.current !== reqSeq) return;
      const apiErr = err as ApiProblemError;
      if (apiErr.status === 401) {
        routerRef.current.replace("/login");
        return;
      }
      setProblem(apiErr);
    } finally {
      if (detailReqSeqRef.current === reqSeq) {
        setLedgerLoading(false);
        setStockDetailLoading(false);
      }
    }
  };

  const handleCreateWarehouse = async (e: React.FormEvent) => {
    e.preventDefault();
    if (!whCode.trim() || !whName.trim()) return;
    setWhBusy(true);
    setWhError(null);
    setWhFeedback(null);
    try {
      const created = await createWarehouse(tenantId, entityId, {
        warehouseCode: whCode.trim(),
        name: whName.trim(),
      });
      setWhCode("");
      setWhName("");
      setWhFeedback({ kind: "warehouse", code: created.warehouseCode });
      await handleRefresh();
    } catch (err) {
      const apiErr = err as ApiProblemError;
      setWhError({ errorCode: apiErr.errorCode, fallback: apiErr.detail || apiErr.title });
    } finally {
      setWhBusy(false);
    }
  };

  const handleCreateLocation = async (e: React.FormEvent) => {
    e.preventDefault();
    const targetWh = locWhId || warehouses[0]?.warehouseId;
    if (!targetWh || !locCode.trim() || !locName.trim()) return;
    setWhBusy(true);
    setWhError(null);
    setWhFeedback(null);
    try {
      const created = await createWarehouseLocation(tenantId, entityId, targetWh, {
        locationCode: locCode.trim(),
        name: locName.trim(),
        zoneType: locZone,
        isDefaultReceiving: locDefault,
      });
      setLocCode("");
      setLocName("");
      setLocDefault(false);
      setWhFeedback({ kind: "location", code: created.locationCode });
      await handleRefresh();
    } catch (err) {
      const apiErr = err as ApiProblemError;
      setWhError({ errorCode: apiErr.errorCode, fallback: apiErr.detail || apiErr.title });
    } finally {
      setWhBusy(false);
    }
  };

  if (loading) {
    return (
      <div className="mx-auto max-w-5xl space-y-4">
        <div className="h-8 w-72 rounded-sm bg-canvas" />
        <div className="h-44 rounded-md border border-hairline bg-surface" />
      </div>
    );
  }

  if (problem && !workspace) {
    return <InventoryErrorCard problem={problem} onRetry={() => setRetryNonce((n) => n + 1)} />;
  }

  const canAccessReceiving = Boolean(
    workspace?.effectivePermissions.some(
      (p) => p === "receiving.read" || p === "receiving.manage" || p === "receiving.accept",
    ),
  );
  const canManageInventory = Boolean(workspace?.effectivePermissions.includes("inventory.manage"));
  const canPrepareLandedCosts = Boolean(workspace?.effectivePermissions.includes("finance.config.manage"));
  const canApproveLandedCosts = Boolean(workspace?.effectivePermissions.includes("finance.journal.approve"));
  const canInspectQuality = Boolean(workspace?.effectivePermissions.includes("quality.inspect"));
  const pendingInspectionCount = (overview?.inspections ?? []).filter((i) => i.status !== "COMPLETED").length;

  return (
    <div className="mx-auto max-w-5xl space-y-5">
      {/* Page Header */}
      <div className="flex flex-wrap items-start justify-between gap-3">
        <div className="space-y-1">
          <Link
            href={`/w/${tenantId}/${entityId}`}
            className="inline-flex min-h-9 items-center gap-1.5 text-xs font-semibold text-pebble hover:text-ink"
          >
            <ArrowLeft className="h-3.5 w-3.5" strokeWidth={1.75} aria-hidden="true" />
            <span>{t.inventory.backToOverview}</span>
          </Link>
          <h1 className="font-display text-2xl font-medium tracking-[-0.02em] text-ink">
            {t.inventory.pageTitle}
          </h1>
          {workspace ? (
            <p className="text-xs text-pebble">
              <span className="font-code font-semibold tabular-nums">
                {workspace.tenant.code} · {workspace.entity.code}
              </span>{" "}
              — {workspace.entity.name} ({workspace.entity.functionalCurrencyCode})
            </p>
          ) : null}
        </div>

        {canAccessReceiving ? (
          <Link
            href={`/w/${tenantId}/${entityId}/receiving`}
            className="inline-flex min-h-10 items-center gap-1.5 rounded-sm border border-hairline bg-surface px-3.5 text-xs font-semibold text-ink hover:bg-canvas"
          >
            <Eye className="h-3.5 w-3.5 shrink-0" strokeWidth={1.75} aria-hidden="true" />
            <span>{t.inventory.openReceivingLink}</span>
          </Link>
        ) : null}
      </div>

      {problem ? (
        <div
          role="alert"
          className="flex items-start gap-2.5 rounded-sm bg-danger-wash px-3.5 py-3 text-sm text-danger"
        >
          <AlertCircle className="mt-0.5 h-4 w-4 shrink-0" strokeWidth={1.75} aria-hidden="true" />
          <span>{problem.detail || problem.title}</span>
        </div>
      ) : null}

      {/* OD-04 & OD-10 Safe Default Policy Notices */}
      <div className="grid grid-cols-1 divide-y divide-hairline overflow-hidden rounded-md border border-hairline bg-surface text-xs leading-5 text-pebble md:grid-cols-2 md:divide-x md:divide-y-0">
        <div className="flex items-start gap-2.5 px-4 py-3">
          <ShieldCheck
            className="mt-0.5 h-4 w-4 shrink-0 text-pebble"
            strokeWidth={1.75}
            aria-hidden="true"
          />
          <span>{t.inventory.od04PolicyBanner}</span>
        </div>
        <div className="flex items-start gap-2.5 px-4 py-3">
          <ShieldCheck
            className="mt-0.5 h-4 w-4 shrink-0 text-pebble"
            strokeWidth={1.75}
            aria-hidden="true"
          />
          <span>{t.inventory.od10PolicyBanner}</span>
        </div>
      </div>

      {/* 4 KPI Summary Cards (ink counters) */}
      <div className="grid grid-cols-2 gap-3 lg:grid-cols-4">
        <div
          data-testid="inv-kpi-items"
          className="rounded-md border border-hairline bg-surface p-3.5"
        >
          <div className="text-xs font-medium text-pebble">
            {t.inventory.stats.stockedItemsWithBalance}
          </div>
          <div className="font-code mt-1 text-lg font-semibold tabular-nums text-ink">
            {String(overview?.totalStockedItemsWithBalance ?? 0)}
          </div>
        </div>

        <div
          data-testid="inv-kpi-carrying"
          className="rounded-md border border-hairline bg-surface p-3.5"
        >
          <div className="text-xs font-medium text-pebble">
            {t.inventory.stats.carryingValueTotal}
          </div>
          <div className="font-code mt-1 text-lg font-semibold tabular-nums text-ink">
            {formatIdr(overview?.totalCarryingValueIdr ?? 0)}
          </div>
        </div>

        <div
          data-testid="inv-kpi-grni"
          className="rounded-md border border-hairline bg-surface p-3.5"
        >
          <div className="text-xs font-medium text-pebble">
            {t.inventory.stats.openGrniTotal}
          </div>
          <div className="font-code mt-1 text-lg font-semibold tabular-nums text-ink">
            {formatIdr(overview?.totalOpenGrniAccrualIdr ?? 0)}
          </div>
        </div>

        <div
          data-testid="inv-kpi-restricted"
          className="rounded-md border border-hairline bg-surface p-3.5"
        >
          <div className="text-xs font-medium text-pebble">
            {t.inventory.stats.restrictedItemCount}
          </div>
          <div
            className={`font-code mt-1 text-lg font-semibold tabular-nums ${
              Number(overview?.restrictedStockItemCount ?? 0) > 0
                ? "text-warn"
                : "text-ink"
            }`}
          >
            {String(overview?.restrictedStockItemCount ?? 0)}
          </div>
        </div>
      </div>

      {/* Tabs + Filters */}
      <div className="flex flex-wrap items-center justify-between gap-3">
        <div
          role="tablist"
          aria-label={t.inventory.tabListLabel}
          className="flex flex-wrap gap-x-5 border-b border-hairline"
        >
          <button
            type="button"
            id="inv-tab-positions"
            role="tab"
            aria-selected={activeTab === "positions"}
            onClick={() => setActiveTab("positions")}
            className={`-mb-px inline-flex min-h-10 items-center gap-1.5 whitespace-nowrap px-1 text-[13px] font-semibold ${
              activeTab === "positions"
                ? "border-b-2 border-cobalt text-ink"
                : "border-b-2 border-transparent text-pebble hover:text-ink"
            }`}
          >
            <Package className="h-4 w-4 shrink-0" strokeWidth={1.75} aria-hidden="true" />
            <span>{t.inventory.tabs.positions}</span>
          </button>

          <button
            type="button"
            id="inv-tab-inspections"
            role="tab"
            aria-selected={activeTab === "inspections"}
            onClick={() => setActiveTab("inspections")}
            className={`-mb-px inline-flex min-h-10 items-center gap-1.5 whitespace-nowrap px-1 text-[13px] font-semibold ${
              activeTab === "inspections"
                ? "border-b-2 border-cobalt text-ink"
                : "border-b-2 border-transparent text-pebble hover:text-ink"
            }`}
          >
            <ClipboardCheck className="h-4 w-4 shrink-0" strokeWidth={1.75} aria-hidden="true" />
            <span>
              {t.inventory.tabs.inspections}
              {pendingInspectionCount > 0 ? ` (${String(pendingInspectionCount)})` : ""}
            </span>
          </button>

          <button
            type="button"
            id="inv-tab-accruals"
            role="tab"
            aria-selected={activeTab === "accruals"}
            onClick={() => setActiveTab("accruals")}
            className={`-mb-px inline-flex min-h-10 items-center gap-1.5 whitespace-nowrap px-1 text-[13px] font-semibold ${
              activeTab === "accruals"
                ? "border-b-2 border-cobalt text-ink"
                : "border-b-2 border-transparent text-pebble hover:text-ink"
            }`}
          >
            <FileSpreadsheet className="h-4 w-4 shrink-0" strokeWidth={1.75} aria-hidden="true" />
            <span>{t.inventory.tabs.accruals}</span>
          </button>

          <button
            type="button"
            id="inv-tab-movements"
            role="tab"
            aria-selected={activeTab === "movements"}
            onClick={() => setActiveTab("movements")}
            className={`-mb-px inline-flex min-h-10 items-center gap-1.5 whitespace-nowrap px-1 text-[13px] font-semibold ${
              activeTab === "movements"
                ? "border-b-2 border-cobalt text-ink"
                : "border-b-2 border-transparent text-pebble hover:text-ink"
            }`}
          >
            <ArrowRightLeft className="h-4 w-4 shrink-0" strokeWidth={1.75} aria-hidden="true" />
            <span>{t.inventory.tabs.movements}</span>
          </button>
        </div>

        <div className="flex flex-wrap items-center gap-2">
          <input
            type="search"
            aria-label={t.inventory.filterSearchLabel}
            placeholder={t.inventory.filterSearchPlaceholder}
            value={searchFilter}
            onChange={(e) => setSearchFilter(e.target.value)}
            onKeyDown={(e) => {
              if (e.key === "Enter") void handleRefresh({ search: searchFilter, stockStatus: statusFilter });
            }}
            className="min-h-10 w-full rounded-sm border border-control bg-surface px-3 text-sm text-ink placeholder:text-pebble sm:w-56"
          />

          {activeTab === "positions" ? (
            <select
              aria-label={t.inventory.filterStatusLabel}
              value={statusFilter}
              onChange={(e) => {
                const nextSt = e.target.value;
                setStatusFilter(nextSt);
                void handleRefresh({ search: searchFilter, stockStatus: nextSt });
              }}
              className="min-h-10 rounded-sm border border-control bg-surface px-3 text-sm text-ink"
            >
              <option value="">{t.inventory.allStockStatuses}</option>
              {(["UNRESTRICTED", "QUALITY_INSPECTION", "BLOCKED"] as const).map((code) => (
                <option key={code} value={code}>
                  {t.inventory.stockStatusLabels[code] ?? code}
                </option>
              ))}
            </select>
          ) : null}

          <button
            type="button"
            disabled={refreshing}
            onClick={() => void handleRefresh({ search: searchFilter, stockStatus: statusFilter })}
            className="inline-flex min-h-9 items-center gap-1.5 rounded-sm border border-hairline bg-surface px-3 text-xs font-semibold text-ink hover:bg-canvas disabled:opacity-60"
          >
            <RefreshCw className="h-3.5 w-3.5" strokeWidth={1.75} aria-hidden="true" />
            <span>{t.inventory.refreshButton}</span>
          </button>

          {canManageInventory ? (
            <button
              type="button"
              id="inv-warehouse-toggle"
              aria-expanded={whPanelOpen}
              onClick={() => setWhPanelOpen((v) => !v)}
              className="inline-flex min-h-9 items-center gap-1.5 rounded-sm border border-hairline bg-surface px-3 text-xs font-semibold text-ink hover:bg-canvas"
            >
              <Building2 className="h-3.5 w-3.5 shrink-0" strokeWidth={1.75} aria-hidden="true" />
              <span>{t.inventory.detailSheet.warehouseToggleLabel}</span>
            </button>
          ) : null}
        </div>
      </div>

      {canManageInventory && whPanelOpen ? (
        <section
          id="inv-warehouse-panel"
          className="overflow-hidden rounded-md border border-hairline bg-surface"
        >
          <div className="flex items-center gap-2 border-b border-hairline bg-canvas px-4 py-2.5">
            <Building2 className="h-4 w-4 text-pebble" strokeWidth={1.75} aria-hidden="true" />
            <h2 className="text-xs font-semibold text-ink">
              {t.inventory.detailSheet.warehouseToggleLabel}
            </h2>
          </div>

          {whError ? (
            <div role="alert" className="flex items-start gap-2 bg-danger-wash px-4 py-2 text-xs text-danger">
              <AlertCircle className="mt-0.5 h-3.5 w-3.5 shrink-0" strokeWidth={1.75} aria-hidden="true" />
              <span>
                {(whError.errorCode && t.inventory.errors[whError.errorCode]) ||
                  whError.fallback ||
                  t.inventory.loadErrorTitle}
              </span>
            </div>
          ) : null}
          {whFeedback ? (
            <div role="status" className="flex items-start gap-2 bg-ok-wash px-4 py-2 text-xs text-ok">
              <CheckCircle2 className="mt-0.5 h-3.5 w-3.5 shrink-0" strokeWidth={1.75} aria-hidden="true" />
              <span>
                {whFeedback.kind === "warehouse"
                  ? t.inventory.detailSheet.warehouseCreatedMsg
                  : t.inventory.detailSheet.locationCreatedMsg}{" "}
                {whFeedback.code}
              </span>
            </div>
          ) : null}

          <div className="grid grid-cols-1 divide-y divide-hairline p-4 lg:grid-cols-2 lg:divide-x lg:divide-y-0">
            <form onSubmit={handleCreateWarehouse} className="space-y-3 pb-4 lg:pb-0 lg:pr-5">
              <h3 className="text-xs font-semibold text-ink">
                {t.inventory.detailSheet.createWarehouseButton}
              </h3>
              <div className="grid grid-cols-1 gap-2 sm:grid-cols-2">
                <label className="block space-y-1">
                  <span className="block text-xs font-medium text-pebble">
                    {t.inventory.detailSheet.warehouseCodeLabel}
                  </span>
                  <input
                    id="inv-wh-code"
                    type="text"
                    value={whCode}
                    onChange={(e) => setWhCode(e.target.value)}
                    placeholder="WH-EXT-01"
                    className="font-code min-h-10 w-full rounded-sm border border-control bg-surface px-3 text-sm text-ink"
                  />
                </label>
                <label className="block space-y-1">
                  <span className="block text-xs font-medium text-pebble">
                    {t.inventory.detailSheet.warehouseNameLabel}
                  </span>
                  <input
                    id="inv-wh-name"
                    type="text"
                    value={whName}
                    onChange={(e) => setWhName(e.target.value)}
                    className="min-h-10 w-full rounded-sm border border-control bg-surface px-3 text-sm text-ink"
                  />
                </label>
              </div>
              <button
                type="submit"
                id="inv-wh-submit"
                disabled={whBusy}
                className="inline-flex min-h-9 items-center rounded-sm border border-hairline bg-surface px-3 text-xs font-semibold text-ink hover:bg-canvas disabled:opacity-60"
              >
                {whBusy ? t.inventory.detailSheet.createBusy : t.inventory.detailSheet.createWarehouseButton}
              </button>
            </form>

            <form onSubmit={handleCreateLocation} className="space-y-3 pt-4 lg:pt-0 lg:pl-5">
              <h3 className="text-xs font-semibold text-ink">
                {t.inventory.detailSheet.createLocationButton}
              </h3>
              <div className="grid grid-cols-1 gap-2 sm:grid-cols-2">
                <label className="block space-y-1">
                  <span className="block text-xs font-medium text-pebble">
                    {t.inventory.detailSheet.warehouseSelectLabel}
                  </span>
                  <select
                    id="inv-loc-wh"
                    value={locWhId || warehouses[0]?.warehouseId || ""}
                    onChange={(e) => setLocWhId(e.target.value)}
                    className="min-h-10 w-full rounded-sm border border-control bg-surface px-3 text-sm text-ink"
                  >
                    {warehouses.map((w) => (
                      <option key={w.warehouseId} value={w.warehouseId}>
                        {w.warehouseCode} — {w.name}
                      </option>
                    ))}
                  </select>
                </label>
                <label className="block space-y-1">
                  <span className="block text-xs font-medium text-pebble">
                    {t.inventory.detailSheet.zoneTypeLabel}
                  </span>
                  <select
                    id="inv-loc-zone"
                    value={locZone}
                    onChange={(e) => setLocZone(e.target.value)}
                    className="min-h-10 w-full rounded-sm border border-control bg-surface px-3 text-sm text-ink"
                  >
                    {WAREHOUSE_ZONE_TYPES.map((zt) => (
                      <option key={zt} value={zt}>
                        {t.inventory.zoneTypeLabels[zt] ?? zt}
                      </option>
                    ))}
                  </select>
                </label>
                <label className="block space-y-1">
                  <span className="block text-xs font-medium text-pebble">
                    {t.inventory.detailSheet.locationCodeLabel}
                  </span>
                  <input
                    id="inv-loc-code"
                    type="text"
                    value={locCode}
                    onChange={(e) => setLocCode(e.target.value)}
                    placeholder="LOC-RACK-C2"
                    className="font-code min-h-10 w-full rounded-sm border border-control bg-surface px-3 text-sm text-ink"
                  />
                </label>
                <label className="block space-y-1">
                  <span className="block text-xs font-medium text-pebble">
                    {t.inventory.detailSheet.locationNameLabel}
                  </span>
                  <input
                    id="inv-loc-name"
                    type="text"
                    value={locName}
                    onChange={(e) => setLocName(e.target.value)}
                    className="min-h-10 w-full rounded-sm border border-control bg-surface px-3 text-sm text-ink"
                  />
                </label>
              </div>
              <div className="flex flex-wrap items-center justify-between gap-2">
                <label className="inline-flex items-center gap-2 text-xs text-pebble">
                  <input
                    id="inv-loc-default"
                    type="checkbox"
                    checked={locDefault}
                    onChange={(e) => setLocDefault(e.target.checked)}
                    className="h-4 w-4 rounded-xs border border-control accent-ink"
                  />
                  <span>{t.inventory.detailSheet.defaultReceivingLabel}</span>
                </label>
                <button
                  type="submit"
                  id="inv-loc-submit"
                  disabled={whBusy || warehouses.length === 0}
                  className="inline-flex min-h-9 items-center rounded-sm bg-ink px-3 text-xs font-semibold text-canvas hover:bg-inkline disabled:opacity-60"
                >
                  {whBusy ? t.inventory.detailSheet.createBusy : t.inventory.detailSheet.createLocationButton}
                </button>
              </div>
            </form>
          </div>
        </section>
      ) : null}

      {/* TAB 1: POSITIONS & VALUATION LEDGER */}
      {activeTab === "positions" ? (
        <div className="space-y-5">
          <section className="overflow-hidden rounded-md border border-hairline bg-surface">
            <div className="flex items-center gap-2 border-b border-hairline bg-canvas px-4 py-2.5">
              <Package className="h-4 w-4 text-pebble" strokeWidth={1.75} aria-hidden="true" />
              <h2 className="text-sm font-semibold text-ink">
                {t.inventory.positionsCardTitle}
              </h2>
            </div>

            {!overview || overview.positions.length === 0 ? (
              <div className="p-8 text-center">
                <h3 className="text-sm font-semibold text-ink">
                  {t.inventory.emptyPositionsTitle}
                </h3>
                <p className="mx-auto mt-1 max-w-lg text-xs text-pebble">
                  {t.inventory.emptyPositionsBody}
                </p>
              </div>
            ) : (
              <div className="md:overflow-x-auto">
                <table className="w-full border-collapse text-left text-[13px]">
                  <thead className="hidden border-b border-hairline bg-canvas font-semibold text-xs text-pebble md:table-header-group">
                    <tr>
                      <th scope="col" className="py-2.5 md:pl-3 md:pr-2.5">
                        {t.inventory.colItem}
                      </th>
                      <th scope="col" className="py-2.5 md:px-2.5 text-right">
                        {t.inventory.colBuckets}
                      </th>
                      <th scope="col" className="py-2.5 md:px-2.5 text-right">
                        {t.inventory.colValuedQty}
                      </th>
                      <th scope="col" className="py-2.5 md:px-2.5 text-right">
                        {t.inventory.colMovingAverageCost}
                      </th>
                      <th scope="col" className="py-2.5 md:px-2.5">
                        {t.inventory.colPoolStatus}
                      </th>
                      <th scope="col" className="py-2.5 md:pl-2.5 md:pr-3 text-right">
                        {t.inventory.colAction}
                      </th>
                    </tr>
                  </thead>
                  <tbody className="divide-y divide-hairline">
                    {overview.positions.map((pos) => {
                      const isSelected = pos.itemId === selectedItemId;
                      const qiScaled = parseScaledBigInt(pos.qualityInspectionBaseQuantity) ?? 0n;
                      const blkScaled = parseScaledBigInt(pos.blockedBaseQuantity) ?? 0n;
                      return (
                        <tr
                          key={pos.stockPositionId}
                          className={`block p-3 md:table-row md:p-0 ${
                            isSelected ? "bg-cobalt-wash" : ""
                          }`}
                        >
                          <td className="flex flex-col gap-0.5 py-1.5 sm:flex-row sm:items-baseline sm:justify-between sm:gap-3 md:table-cell md:py-2.5 md:pl-3 md:pr-2.5">
                            <span className="font-medium text-pebble md:hidden">
                              {t.inventory.colItem}
                            </span>
                            <div className="sm:text-right md:text-left">
                              <div className="font-code font-semibold tabular-nums text-ink">
                                {pos.itemCode}
                              </div>
                              <div className="text-pebble">
                                {pos.itemName} ({pos.baseUomCode})
                              </div>
                              {pos.lotTrackingPolicy !== "NONE" || Number(pos.pendingInspectionCount) > 0 ? (
                                <div className="mt-0.5 flex flex-wrap items-center gap-1.5 text-xs">
                                  {pos.lotTrackingPolicy !== "NONE" ? (
                                    <span className="rounded-sm border border-hairline bg-canvas px-1.5 py-0.5 text-pebble">
                                      {t.inventory.lotPolicyLabels[pos.lotTrackingPolicy] ?? pos.lotTrackingPolicy}
                                    </span>
                                  ) : null}
                                  {Number(pos.pendingInspectionCount) > 0 ? (
                                    <span className="inline-flex items-center gap-1.5 rounded-full bg-warn-wash px-2.5 py-1 font-semibold text-warn">
                                      <Clock className="h-3.5 w-3.5 shrink-0" strokeWidth={1.75} aria-hidden="true" />
                                      <span>
                                        {t.inventory.inspectionsTab.pendingPrefix}: {String(pos.pendingInspectionCount)}
                                      </span>
                                    </span>
                                  ) : null}
                                </div>
                              ) : null}
                            </div>
                          </td>

                          <td className="flex flex-col gap-0.5 py-1.5 sm:flex-row sm:items-baseline sm:justify-between sm:gap-3 md:table-cell md:py-2.5 md:px-2.5 md:text-right">
                            <span className="font-medium text-pebble md:hidden">
                              {t.inventory.colBuckets}
                            </span>
                            <div className="tabular-nums">
                              <div className="text-ink">
                                <span className="text-pebble">
                                  {t.inventory.bucketCodes.unrestricted}{" "}
                                </span>
                                <span className="font-code">
                                  {formatQuantityValue(pos.unrestrictedBaseQuantity, locale)}
                                </span>
                                {qiScaled > 0n ? (
                                  <>
                                    {" · "}
                                    <span className="text-pebble">
                                      {t.inventory.bucketCodes.qi}{" "}
                                    </span>
                                    <span className="font-code">
                                      {formatQuantityValue(pos.qualityInspectionBaseQuantity, locale)}
                                    </span>
                                  </>
                                ) : null}
                                {blkScaled > 0n ? (
                                  <>
                                    {" · "}
                                    <span className="text-pebble">
                                      {t.inventory.bucketCodes.blocked}{" "}
                                    </span>
                                    <span className="font-code">
                                      {formatQuantityValue(pos.blockedBaseQuantity, locale)}
                                    </span>
                                  </>
                                ) : null}
                              </div>
                              <div className="text-xs text-pebble">
                                {t.inventory.bucketCodes.available}:{" "}
                                <span className="font-code">
                                  {formatQuantityValue(pos.availableBaseQuantity, locale)} {pos.baseUomCode}
                                </span>
                              </div>
                            </div>
                          </td>

                          <td className="flex flex-col gap-0.5 py-1.5 sm:flex-row sm:items-baseline sm:justify-between sm:gap-3 md:table-cell md:py-2.5 md:px-2.5 md:text-right">
                            <span className="font-medium text-pebble md:hidden">
                              {t.inventory.colValuedQty}
                            </span>
                            <span className="font-code font-semibold tabular-nums md:whitespace-nowrap text-ink">
                              {formatQuantityValue(pos.totalValuedOnHandBaseQuantity, locale)} {pos.baseUomCode}
                            </span>
                          </td>

                          <td className="flex flex-col gap-0.5 py-1.5 sm:flex-row sm:items-baseline sm:justify-between sm:gap-3 md:table-cell md:py-2.5 md:px-2.5 md:text-right">
                            <span className="font-medium text-pebble md:hidden">
                              {t.inventory.colMovingAverageCost}
                            </span>
                            <div className="font-code tabular-nums">
                              <div className="font-semibold text-ink">
                                {formatUnitCostIdr(pos.movingAverageUnitCost)} / {pos.baseUomCode}
                              </div>
                              <div className="text-xs text-pebble">
                                {formatIdr(pos.carryingValueAmount)}
                              </div>
                            </div>
                          </td>

                          <td className="flex flex-col gap-0.5 py-1.5 sm:flex-row sm:items-baseline sm:justify-between sm:gap-3 md:table-cell md:py-2.5 md:px-2.5">
                            <span className="font-medium text-pebble md:hidden">
                              {t.inventory.colPoolStatus}
                            </span>
                            <div>
                              <PoolStatusBadge
                                status={pos.poolStatus}
                                label={t.inventory.poolStatusLabels[pos.poolStatus] ?? pos.poolStatus}
                              />
                            </div>
                          </td>

                          <td className="flex flex-col gap-0.5 py-1.5 sm:flex-row sm:items-center sm:justify-between sm:gap-3 md:table-cell md:py-2.5 md:pl-2.5 md:pr-3 md:text-right">
                            <span className="font-medium text-pebble md:hidden">
                              {t.inventory.colAction}
                            </span>
                            <button
                              type="button"
                              onClick={() => void handleInspectItem(pos.itemId)}
                              className={`inline-flex min-h-9 self-start items-center justify-center whitespace-nowrap rounded-sm border px-3 text-xs font-semibold sm:self-auto ${
                                isSelected
                                  ? "border-cobalt-line bg-cobalt-wash text-ink"
                                  : "border-hairline bg-surface text-ink hover:bg-canvas"
                              }`}
                            >
                              {isSelected ? t.inventory.activeLedgerButton : t.inventory.inspectLedgerButton}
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

          <InventoryStockDetailSheet
            key={stockDetail?.itemId ?? "none"}
            tenantId={tenantId}
            entityId={entityId}
            detail={stockDetail}
            detailLoading={stockDetailLoading}
            locations={overview?.locations ?? []}
            canManageInventory={canManageInventory}
            canInspectQuality={canInspectQuality}
            onAuthExpired={() => routerRef.current.replace("/login")}
            onOperationCompleted={async () => {
              await handleRefresh();
            }}
          />

          {/* Item Sequential Moving-Average Ledger Sheet */}
          <section
            id="inv-item-ledger-sheet"
            className="overflow-hidden rounded-md border border-hairline bg-surface"
          >
            <div className="flex flex-wrap items-center justify-between gap-2 border-b border-hairline bg-canvas px-4 py-2.5">
              <div className="flex items-center gap-2">
                <ShieldCheck
                  className="h-4 w-4 text-pebble"
                  strokeWidth={1.75}
                  aria-hidden="true"
                />
                <h2 className="text-sm font-semibold text-ink">
                  {t.inventory.ledgerCardTitle}
                </h2>
              </div>
              {ledgerData ? (
                <span className="font-code text-xs font-semibold tabular-nums text-pebble">
                  {ledgerData.itemCode} — {formatQuantityValue(ledgerData.currentValuedBaseQuantity, locale)}{" "}
                  {ledgerData.baseUomCode} · {formatUnitCostIdr(ledgerData.currentMovingAverageUnitCost)} /{" "}
                  {ledgerData.baseUomCode}
                </span>
              ) : null}
            </div>

            {ledgerLoading ? (
              <div className="p-6 text-xs text-pebble">{t.inventory.loadingLedger}</div>
            ) : !ledgerData ? (
              <div className="p-6 text-center text-xs text-pebble">
                {t.inventory.selectItemPrompt}
              </div>
            ) : ledgerData.entries.length === 0 ? (
              <div className="p-6 text-center text-xs text-pebble">
                {t.inventory.emptyLedgerEntries}
              </div>
            ) : (
              <div className="md:overflow-x-auto">
                <table className="w-full border-collapse text-left text-[13px]">
                  <thead className="hidden border-b border-hairline bg-canvas font-semibold text-xs text-pebble md:table-header-group">
                    <tr>
                      <th scope="col" className="py-2 md:pl-3 md:pr-2">
                        {t.inventory.colLedgerSeq}
                      </th>
                      <th scope="col" className="py-2 md:px-2">
                        {t.inventory.colLedgerSource}
                      </th>
                      <th scope="col" className="py-2 md:px-2 text-right">
                        {t.inventory.colLedgerDelta}
                      </th>
                      <th scope="col" className="py-2 md:px-2 text-right">
                        {t.inventory.colLedgerBeforeAfterCost}
                      </th>
                      <th scope="col" className="py-2 md:pl-2 md:pr-3 text-right">
                        {t.inventory.colLedgerCarrying}
                      </th>
                    </tr>
                  </thead>
                  <tbody className="divide-y divide-hairline">
                    {ledgerData.entries.map((entry) => (
                      <tr key={entry.valuationEntryId} className="block p-3 md:table-row md:p-0">
                        <td className="flex flex-col gap-0.5 py-1.5 sm:flex-row sm:items-baseline sm:justify-between sm:gap-3 md:table-cell md:py-2.5 md:pl-3 md:pr-2">
                          <span className="font-medium text-pebble md:hidden">
                            {t.inventory.colLedgerSeq}
                          </span>
                          <span className="font-code font-semibold tabular-nums text-ink">
                            #{String(entry.poolSequenceNumber)}
                          </span>
                        </td>

                        <td className="flex flex-col gap-0.5 py-1.5 sm:flex-row sm:items-baseline sm:justify-between sm:gap-3 md:table-cell md:py-2.5 md:px-2">
                          <span className="font-medium text-pebble md:hidden">
                            {t.inventory.colLedgerSource}
                          </span>
                          <div className="sm:text-right md:text-left">
                            <div className="font-code font-semibold tabular-nums text-ink">
                              {entry.postingDate} · {entry.sourceDocumentNumber}
                            </div>
                            <div className="text-xs text-pebble">
                              <span>{t.inventory.entryTypeLabels[entry.entryType] ?? entry.entryType}</span>
                              {" · "}
                              <span className="font-code tabular-nums">
                                {entry.movementNumber ?? "—"}
                                {entry.journalNumber ? ` · ${entry.journalNumber}` : ""}
                              </span>
                            </div>
                          </div>
                        </td>

                        <td className="flex flex-col gap-0.5 py-1.5 sm:flex-row sm:items-baseline sm:justify-between sm:gap-3 md:table-cell md:py-2.5 md:px-2 md:text-right">
                          <span className="font-medium text-pebble md:hidden">
                            {t.inventory.colLedgerDelta}
                          </span>
                          <div className="font-code tabular-nums">
                            <div className="text-ink">
                              {formatSignedQuantityValue(entry.quantityDelta, locale)}
                              {Number(entry.unitCostApplied) > 0
                                ? ` @ ${formatUnitCostIdr(entry.unitCostApplied)}`
                                : ""}
                            </div>
                            <div className="text-xs text-pebble">
                              {Number(entry.valueDelta) > 0 ? `+${formatIdr(entry.valueDelta)}` : formatIdr(entry.valueDelta)}
                            </div>
                          </div>
                        </td>

                        <td className="flex flex-col gap-0.5 py-1.5 sm:flex-row sm:items-baseline sm:justify-between sm:gap-3 md:table-cell md:py-2.5 md:px-2 md:text-right">
                          <span className="font-medium text-pebble md:hidden">
                            {t.inventory.colLedgerBeforeAfterCost}
                          </span>
                          <div className="font-code tabular-nums">
                            <div className="font-semibold text-ink">
                              {formatUnitCostIdr(entry.previousMovingAverageCost)} →{" "}
                              {formatUnitCostIdr(entry.newMovingAverageCost)}
                            </div>
                          </div>
                        </td>

                        <td className="flex flex-col gap-0.5 py-1.5 sm:flex-row sm:items-baseline sm:justify-between sm:gap-3 md:table-cell md:py-2.5 md:pl-2 md:pr-3 md:text-right">
                          <span className="font-medium text-pebble md:hidden">
                            {t.inventory.colLedgerCarrying}
                          </span>
                          <div className="font-code tabular-nums">
                            <div className="font-semibold text-ink">
                              {formatIdr(entry.newPoolCarryingValue)}
                            </div>
                            <div className="text-xs text-pebble">
                              {formatQuantityValue(entry.newPoolBaseQuantity, locale)} {ledgerData.baseUomCode}
                            </div>
                          </div>
                        </td>
                      </tr>
                    ))}
                  </tbody>
                </table>
              </div>
            )}
          </section>
        </div>
      ) : null}

      {/* TAB 2: QUALITY INSPECTIONS */}
      {activeTab === "inspections" ? (
        <section
          id="inv-inspections-panel"
          className="overflow-hidden rounded-md border border-hairline bg-surface"
        >
          <div className="flex items-center gap-2 border-b border-hairline bg-canvas px-4 py-2.5">
            <ClipboardCheck className="h-4 w-4 text-pebble" strokeWidth={1.75} aria-hidden="true" />
            <h2 className="text-sm font-semibold text-ink">
              {t.inventory.inspectionsTab.cardTitle}
            </h2>
          </div>

          {!overview || overview.inspections.length === 0 ? (
            <div className="p-8 text-center">
              <h3 className="text-sm font-semibold text-ink">
                {t.inventory.inspectionsTab.emptyTitle}
              </h3>
              <p className="mx-auto mt-1 max-w-lg text-xs text-pebble">
                {t.inventory.inspectionsTab.emptyBody}
              </p>
            </div>
          ) : (
            <div className="md:overflow-x-auto">
              <table className="w-full border-collapse text-left text-[13px]">
                <thead className="hidden border-b border-hairline bg-canvas font-semibold text-xs text-pebble md:table-header-group">
                  <tr>
                    <th scope="col" className="py-2.5 md:pl-3 md:pr-2.5">{t.inventory.inspectionsTab.colInspectionRef}</th>
                    <th scope="col" className="py-2.5 md:px-2.5">{t.inventory.inspectionsTab.colSourceLot}</th>
                    <th scope="col" className="py-2.5 md:px-2.5 text-right">{t.inventory.inspectionsTab.colQuantities}</th>
                    <th scope="col" className="py-2.5 md:pl-2.5 md:pr-3 text-right">{t.inventory.inspectionsTab.colStatusAction}</th>
                  </tr>
                </thead>
                <tbody className="divide-y divide-hairline">
                  {overview.inspections.map((insp) => (
                    <tr key={insp.receiptInspectionId} className="block p-3 md:table-row md:p-0">
                      <td className="py-1 md:table-cell md:py-2.5 md:pl-3 md:pr-2.5">
                        <div className="font-code font-semibold text-ink">{insp.inspectionNumber}</div>
                        <div className="font-code text-xs text-pebble">
                          {insp.acceptanceNumber} · {insp.receiptNumber}
                        </div>
                      </td>
                      <td className="py-1 md:table-cell md:py-2.5 md:px-2.5">
                        <div className="font-code font-semibold text-ink">
                          {insp.itemCode} — {insp.itemName}
                        </div>
                        <div className="font-code text-xs text-pebble">
                          {insp.quarantineLocationCode}{insp.lotNumber ? ` · ${insp.lotNumber}` : ""}
                        </div>
                      </td>
                      <td className="py-1 md:table-cell md:py-2.5 md:px-2.5 md:text-right">
                        <div className="font-code font-semibold tabular-nums text-ink">
                          {formatQuantityValue(insp.pendingBaseQuantity, locale)} /{" "}
                          {formatQuantityValue(insp.releasedBaseQuantity, locale)} /{" "}
                          {formatQuantityValue(insp.blockedBaseQuantity, locale)} {insp.baseUomCode}
                        </div>
                        <div className="text-xs text-pebble">
                          {t.inventory.inspectionsTab.pendingPrefix} / {t.inventory.inspectionsTab.releasedPrefix} / {t.inventory.inspectionsTab.blockedPrefix}
                        </div>
                      </td>
                      <td className="py-1 md:table-cell md:py-2.5 md:pl-2.5 md:pr-3 md:text-right">
                        <div className="flex flex-wrap items-center gap-2 md:justify-end">
                          <InspectionStatusBadge
                            status={insp.status}
                            label={t.inventory.inspectionStatusLabels[insp.status] ?? insp.status}
                          />
                          <button
                            type="button"
                            onClick={() => {
                              setActiveTab("positions");
                              void handleInspectItem(insp.itemId);
                            }}
                            className="inline-flex min-h-9 items-center rounded-sm border border-hairline bg-surface px-2.5 text-xs font-semibold text-ink hover:bg-canvas"
                          >
                            {t.inventory.inspectionsTab.openItemButton}
                          </button>
                        </div>
                      </td>
                    </tr>
                  ))}
                </tbody>
              </table>
            </div>
          )}
        </section>
      ) : null}

      {/* TAB 3: OPEN GRNI ACCRUALS */}
      {activeTab === "accruals" ? (
        <section className="overflow-hidden rounded-md border border-hairline bg-surface">
          <div className="flex items-center gap-2 border-b border-hairline bg-canvas px-4 py-2.5">
            <FileSpreadsheet className="h-4 w-4 text-pebble" strokeWidth={1.75} aria-hidden="true" />
            <h2 className="text-sm font-semibold text-ink">
              {t.inventory.accrualsCardTitle}
            </h2>
          </div>

          {!overview || overview.openAccruals.length === 0 ? (
            <div className="p-8 text-center">
              <h3 className="text-sm font-semibold text-ink">
                {t.inventory.emptyAccrualsTitle}
              </h3>
              <p className="mx-auto mt-1 max-w-lg text-xs text-pebble">
                {t.inventory.emptyAccrualsBody}
              </p>
            </div>
          ) : (
            <div className="md:overflow-x-auto">
              <table className="w-full border-collapse text-left text-[13px]">
                <thead className="hidden border-b border-hairline bg-canvas font-semibold text-xs text-pebble md:table-header-group">
                  <tr>
                    <th scope="col" className="py-2.5 md:pl-3 md:pr-2.5">
                      {t.inventory.colAccrualRef}
                    </th>
                    <th scope="col" className="py-2.5 md:px-2.5">
                      {t.inventory.colSourceChain}
                    </th>
                    <th scope="col" className="py-2.5 md:px-2.5">
                      {t.inventory.colSupplier}
                    </th>
                    <th scope="col" className="py-2.5 md:px-2.5 text-right">
                      {t.inventory.colOpenVsAccrued}
                    </th>
                    <th scope="col" className="py-2.5 md:pl-2.5 md:pr-3">
                      {t.inventory.colAccrualStatus}
                    </th>
                  </tr>
                </thead>
                <tbody className="divide-y divide-hairline">
                  {overview.openAccruals.map((acc) => (
                    <tr key={acc.receiptAccrualId} className="block p-3 md:table-row md:p-0">
                      <td className="flex flex-col gap-0.5 py-1.5 sm:flex-row sm:items-baseline sm:justify-between sm:gap-3 md:table-cell md:py-2.5 md:pl-3 md:pr-2.5">
                        <span className="font-medium text-pebble md:hidden">
                          {t.inventory.colAccrualRef}
                        </span>
                        <div className="font-code tabular-nums sm:text-right md:text-left">
                          <div className="font-semibold text-ink">{acc.accrualNumber}</div>
                          <div className="text-xs text-pebble">{acc.postingDate}</div>
                        </div>
                      </td>

                      <td className="flex flex-col gap-0.5 py-1.5 sm:flex-row sm:items-baseline sm:justify-between sm:gap-3 md:table-cell md:py-2.5 md:px-2.5">
                        <span className="font-medium text-pebble md:hidden">
                          {t.inventory.colSourceChain}
                        </span>
                        <div className="font-code tabular-nums sm:text-right md:text-left">
                          <div className="font-semibold text-ink">
                            {acc.acceptanceNumber} · {acc.receiptNumber}
                          </div>
                          <div className="text-xs text-pebble">
                            {acc.poNumber} · {acc.journalNumber}
                          </div>
                        </div>
                      </td>

                      <td className="flex flex-col gap-0.5 py-1.5 sm:flex-row sm:items-baseline sm:justify-between sm:gap-3 md:table-cell md:py-2.5 md:px-2.5">
                        <span className="font-medium text-pebble md:hidden">
                          {t.inventory.colSupplier}
                        </span>
                        <div className="sm:text-right md:text-left">
                          <div className="font-medium text-ink">{acc.supplierName}</div>
                          <div className="font-code text-xs text-pebble">{acc.supplierCode}</div>
                        </div>
                      </td>

                      <td className="flex flex-col gap-0.5 py-1.5 sm:flex-row sm:items-baseline sm:justify-between sm:gap-3 md:table-cell md:py-2.5 md:px-2.5 md:text-right">
                        <span className="font-medium text-pebble md:hidden">
                          {t.inventory.colOpenVsAccrued}
                        </span>
                        <div className="font-code tabular-nums">
                          <div className="font-semibold text-ink">
                            {formatIdr(acc.remainingOpenAmount)}
                          </div>
                          <div className="text-xs text-pebble">
                            / {formatIdr(acc.accruedAmount)}
                          </div>
                        </div>
                      </td>

                      <td className="flex flex-col gap-0.5 py-1.5 sm:flex-row sm:items-baseline sm:justify-between sm:gap-3 md:table-cell md:py-2.5 md:pl-2.5 md:pr-3">
                        <span className="font-medium text-pebble md:hidden">
                          {t.inventory.colAccrualStatus}
                        </span>
                        <div>
                          <AccrualStatusBadge
                            status={acc.status}
                            label={t.inventory.accrualStatusLabels[acc.status] ?? acc.status}
                          />
                        </div>
                      </td>
                    </tr>
                  ))}
                </tbody>
              </table>
            </div>
          )}
        </section>
      ) : null}

      {/* TAB 3: RECENT STOCK MOVEMENTS */}
      {activeTab === "movements" ? (
        <section className="overflow-hidden rounded-md border border-hairline bg-surface">
          <div className="flex items-center gap-2 border-b border-hairline bg-canvas px-4 py-2.5">
            <ArrowRightLeft className="h-4 w-4 text-pebble" strokeWidth={1.75} aria-hidden="true" />
            <h2 className="text-sm font-semibold text-ink">
              {t.inventory.movementsCardTitle}
            </h2>
          </div>

          {!overview || overview.recentMovements.length === 0 ? (
            <div className="p-8 text-center">
              <h3 className="text-sm font-semibold text-ink">
                {t.inventory.emptyMovementsTitle}
              </h3>
              <p className="mx-auto mt-1 max-w-lg text-xs text-pebble">
                {t.inventory.emptyMovementsBody}
              </p>
            </div>
          ) : (
            <div className="md:overflow-x-auto">
              <table className="w-full border-collapse text-left text-[13px]">
                <thead className="hidden border-b border-hairline bg-canvas font-semibold text-xs text-pebble md:table-header-group">
                  <tr>
                    <th scope="col" className="py-2.5 md:pl-3 md:pr-2.5">
                      {t.inventory.colMovementRef}
                    </th>
                    <th scope="col" className="py-2.5 md:px-2.5">
                      {t.inventory.colMovementType}
                    </th>
                    <th scope="col" className="py-2.5 md:px-2.5 text-right">
                      {t.inventory.colMovementQtyVal}
                    </th>
                    <th scope="col" className="py-2.5 md:pl-2.5 md:pr-3">
                      {t.inventory.colMovementActor}
                    </th>
                  </tr>
                </thead>
                <tbody className="divide-y divide-hairline">
                  {overview.recentMovements.map((mov) => (
                    <tr key={mov.stockMovementId} className="block p-3 md:table-row md:p-0">
                      <td className="flex flex-col gap-0.5 py-1.5 sm:flex-row sm:items-baseline sm:justify-between sm:gap-3 md:table-cell md:py-2.5 md:pl-3 md:pr-2.5">
                        <span className="font-medium text-pebble md:hidden">
                          {t.inventory.colMovementRef}
                        </span>
                        <div className="font-code tabular-nums sm:text-right md:text-left">
                          <div className="font-semibold text-ink">{mov.movementNumber}</div>
                          <div className="text-xs text-pebble">{mov.postingDate}</div>
                        </div>
                      </td>

                      <td className="flex flex-col gap-0.5 py-1.5 sm:flex-row sm:items-baseline sm:justify-between sm:gap-3 md:table-cell md:py-2.5 md:px-2.5">
                        <span className="font-medium text-pebble md:hidden">
                          {t.inventory.colMovementType}
                        </span>
                        <div className="sm:text-right md:text-left">
                          <div className="font-medium text-ink">
                            {t.inventory.movementTypeLabels[mov.movementType] ?? mov.movementType}
                          </div>
                          <div className="text-xs text-pebble">
                            <span className="font-code tabular-nums">{mov.sourceDocumentNumber}</span>
                            {" · "}
                            <span className="font-code tabular-nums">{String(mov.lineCount)}</span>{" "}
                            {locale === "en-US" ? "lines" : "baris"}
                          </div>
                        </div>
                      </td>

                      <td className="flex flex-col gap-0.5 py-1.5 sm:flex-row sm:items-baseline sm:justify-between sm:gap-3 md:table-cell md:py-2.5 md:px-2.5 md:text-right">
                        <span className="font-medium text-pebble md:hidden">
                          {t.inventory.colMovementQtyVal}
                        </span>
                        <div className="font-code tabular-nums">
                          <div className="font-semibold whitespace-nowrap text-ink">
                            {mov.movementType === "OPERATIONAL_ISSUE" ||
                            mov.movementType === "PURCHASE_RETURN_OUTBOUND"
                              ? "-"
                              : "+"}
                            {formatQuantityValue(mov.totalBaseQuantity, locale)}
                          </div>
                          <div className="text-xs text-pebble">
                            {formatIdr(mov.totalValuationAmount)}
                          </div>
                        </div>
                      </td>

                      <td className="flex flex-col gap-0.5 py-1.5 sm:flex-row sm:items-baseline sm:justify-between sm:gap-3 md:table-cell md:py-2.5 md:pl-2.5 md:pr-3">
                        <span className="font-medium text-pebble md:hidden">
                          {t.inventory.colMovementActor}
                        </span>
                        <div className="sm:text-right md:text-left">
                          <div className="font-code break-words text-ink">
                            {mov.createdByEmail.replace("@", "\u200B@")}
                          </div>
                          <div className="font-code text-xs tabular-nums text-pebble">
                            {formatJakartaDateTime(mov.createdAtUtc, locale)}
                          </div>
                        </div>
                      </td>
                    </tr>
                  ))}
                </tbody>
              </table>
            </div>
          )}
        </section>
      ) : null}
      {workspace && (canPrepareLandedCosts || canApproveLandedCosts || workspace.effectivePermissions.includes("finance.read")) && (
        <LandedCostPanel tenantId={tenantId} entityId={entityId} currency={workspace.entity.functionalCurrencyCode}
          canPrepare={canPrepareLandedCosts} canApprove={canApproveLandedCosts} />
      )}
      {tenantId && entityId ? <InventoryOperationsPanel tenantId={tenantId} entityId={entityId} /> : null}
    </div>
  );
}

export default function InventoryPage() {
  const params = useParams<{ tenantId: string; entityId: string }>();
  const tenantId = typeof params?.tenantId === "string" ? params.tenantId : "";
  const entityId = typeof params?.entityId === "string" ? params.entityId : "";

  return <InventorySheet key={`${tenantId}:${entityId}`} tenantId={tenantId} entityId={entityId} />;
}
