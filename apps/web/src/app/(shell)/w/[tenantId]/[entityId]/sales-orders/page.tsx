"use client";

import React, { Suspense, useCallback, useEffect, useMemo, useRef, useState } from "react";
import Link from "next/link";
import { useParams, useRouter, useSearchParams } from "next/navigation";
import {
  AlertCircle,
  ArrowLeft,
  CheckCircle2,
  ChevronDown,
  ChevronUp,
  Eye,
  Plus,
  RefreshCw,
  ShieldCheck,
  Trash2,
} from "lucide-react";
import {
  ApiProblemError,
  createSalesOrder,
  EntityWorkspaceDetailResponse,
  fetchEntityWorkspaceDetail,
  fetchSalesOrderDetail,
  fetchSalesOrders,
  fetchSalesOrdersReferenceData,
  SalesOrderDetailDto,
  SalesOrderListResponse,
  SalesOrderRevisionDto,
  SalesOrdersReferenceDataResponse,
  updateSalesOrderRevision,
} from "@/lib/api/client";
import { useSessionUser } from "@/components/AppShell";
import { SalesOrderDetailSheet, SalesStatusBadge } from "@/components/sales/SalesOrderDetailSheet";
import { formatIdr, formatJakartaDateTime, todayJakartaDate } from "@/lib/i18n/messages";
import { useLocale } from "@/lib/i18n/LocaleProvider";
import { usePublishAskAtheraRecord, useAskAtheraOptional } from "@/components/assistant/AskAtheraProvider";
import { ProposalReviewNotice, type ProposalPayload, useProposalMessages } from "@/components/assistant/ProposalReviewNotice";
import { assistantApi } from "@/lib/api/assistant";

type SalesTab = "orders" | "editor" | "queue";

type ProposalLineMeta = {
  printed: {
    itemCode?: string | null;
    description?: string | null;
    quantity?: string | null;
    unit?: string | null;
    unitPrice?: string | null;
    amount?: string | null;
  };
  flags: string[];
  candidates: { itemId: string; itemCode?: string; name?: string }[];
};

type ProposalReviewState =
  | { phase: "idle" }
  | { phase: "active"; proposalId: string; fileName: string; payload: ProposalPayload; lineMeta: ProposalLineMeta[]; decided?: { kind: "saved" | "dismissed" | "unavailable"; number?: string | null; recordId?: string | null } }
  | { phase: "blocked"; kind: "saved" | "dismissed" | "unavailable"; number?: string | null; recordId?: string | null };

interface DraftLineRow {
  lineageLineKey: string | null;
  itemId: string;
  orderedUomId: string;
  quantity: string;
  unitPrice: string;
  taxCodeId: string;
}

function emptyDraftLine(ref: SalesOrdersReferenceDataResponse | null): DraftLineRow {
  const firstItem = ref?.items[0];
  const defaultUom =
    firstItem?.allowedUoms.find((u) => u.uomId === firstItem.defaultSalesUomId) ??
    firstItem?.allowedUoms[0];
  const firstTax = ref?.outputTaxCodes[0];
  return {
    lineageLineKey: null,
    itemId: firstItem?.itemId ?? "",
    orderedUomId: defaultUom?.uomId ?? "",
    quantity: "",
    unitPrice: "",
    taxCodeId: firstTax?.taxCodeId ?? "",
  };
}

export default function SalesOrdersPage() {
  const params = useParams<{ tenantId: string; entityId: string }>();
  const tenantId = typeof params?.tenantId === "string" ? params.tenantId : "";
  const entityId = typeof params?.entityId === "string" ? params.entityId : "";

  return (
    <Suspense fallback={null}>
      <SalesOrdersSheet key={`${tenantId}:${entityId}`} tenantId={tenantId} entityId={entityId} />
    </Suspense>
  );
}

function SalesOrdersSheet({ tenantId, entityId }: { tenantId: string; entityId: string }) {
  const searchParams = useSearchParams();
  const openId = searchParams.get("open");
  const handledOpenRef = useRef<string | null>(null);
  const router = useRouter();
  const user = useSessionUser();
  const { locale, t } = useLocale();
  const st = t.salesOrders;

  const [workspace, setWorkspace] = useState<EntityWorkspaceDetailResponse | null>(null);
  const [refData, setRefData] = useState<SalesOrdersReferenceDataResponse | null>(null);
  const [ordersData, setOrdersData] = useState<SalesOrderListResponse | null>(null);
  const [loading, setLoading] = useState(true);
  const [accessDenied, setAccessDenied] = useState(false);
  const [loadError, setLoadError] = useState<string | null>(null);
  const [refreshing, setRefreshing] = useState(false);

  const [activeTab, setActiveTab] = useState<SalesTab>("orders");
  const [policyOpen, setPolicyOpen] = useState(false);
  const [selectedDetail, setSelectedDetail] = useState<SalesOrderDetailDto | null>(null);

  usePublishAskAtheraRecord(
    selectedDetail
      ? {
          recordType: "SALES_ORDER",
          recordId: selectedDetail.salesOrderId,
          number: selectedDetail.soNumber ?? selectedDetail.draftCode,
        }
      : null,
  );
  const [actionError, setActionError] = useState<string | null>(null);

  const [statusFilter, setStatusFilter] = useState("");
  const [searchFilter, setSearchFilter] = useState("");

  // Editor state
  const [editingOrderId, setEditingOrderId] = useState<string | null>(null);
  const [editingRevisionId, setEditingRevisionId] = useState<string | null>(null);
  const [editingRevNumber, setEditingRevNumber] = useState<number>(1);
  const [customerId, setCustomerId] = useState("");
  const [orderDate, setOrderDate] = useState(todayJakartaDate);
  const [requestedDate, setRequestedDate] = useState("");
  const [termsDays, setTermsDays] = useState("14");
  const [customerRef, setCustomerRef] = useState("");
  const [deliveryAddress, setDeliveryAddress] = useState("");
  const [changeReason, setChangeReason] = useState("");
  const [notes, setNotes] = useState("");
  const [draftLines, setDraftLines] = useState<DraftLineRow[]>([]);
  const [savingDraft, setSavingDraft] = useState(false);
  const assistantProposalParam = searchParams.get("assistantProposal");
  const handledProposalRef = useRef<string | null>(null);
  const [proposalReview, setProposalReview] = useState<ProposalReviewState>({ phase: "idle" });
  const noticeRef = useRef<HTMLDivElement | null>(null);
  const noticeScrolledRef = useRef(false);
  const am = useProposalMessages();
  const askAtheraCtx = useAskAtheraOptional();

  const mapError = useCallback(
    (err: unknown): string => {
      const problem = err as Partial<ApiProblemError>;
      if (problem && typeof problem === "object" && (typeof problem.errorCode === "string" || typeof problem.detail === "string")) {
        const mapped = problem.errorCode ? st.errors[problem.errorCode] : undefined;
        if (mapped) return mapped;
        return problem.detail || problem.title || t.login.errors.upstream_unavailable;
      }
      return t.login.errors.upstream_unavailable;
    },
    [st.errors, t.login.errors.upstream_unavailable],
  );

  const applyDefaults = useCallback(
    (ws: EntityWorkspaceDetailResponse, rf: SalesOrdersReferenceDataResponse, list: SalesOrderListResponse) => {
      setWorkspace(ws);
      setRefData(rf);
      setOrdersData(list);
      if (rf.customers.length > 0) {
        setCustomerId((prev) => {
          if (prev) return prev;
          setTermsDays(String(rf.customers[0].defaultPaymentTermsDays));
          return rf.customers[0].partnerId;
        });
      }
      setDraftLines((prev) => (prev.length > 0 ? prev : [emptyDraftLine(rf)]));
    },
    [],
  );

  const loadSnapshot = useCallback(async () => {
    const [ws, rf, list] = await Promise.all([
      fetchEntityWorkspaceDetail(tenantId, entityId),
      fetchSalesOrdersReferenceData(tenantId, entityId),
      fetchSalesOrders(tenantId, entityId, {
        status: statusFilter || undefined,
        search: searchFilter.trim() || undefined,
      }),
    ]);
    return { ws, rf, list };
  }, [tenantId, entityId, statusFilter, searchFilter]);

  const loadData = useCallback(
    async (silent = false) => {
      if (!tenantId || !entityId) return;
      if (silent) setRefreshing(true);
      else setLoading(true);
      setLoadError(null);
      setAccessDenied(false);
      try {
        const { ws, rf, list } = await loadSnapshot();
        applyDefaults(ws, rf, list);
      } catch (err) {
        const problem = err as Partial<ApiProblemError>;
        if (typeof problem.status === "number") {
          if (problem.status === 401) {
            router.replace("/login");
            return;
          }
          if (problem.status === 403 || problem.status === 404) {
            setAccessDenied(true);
            return;
          }
          setLoadError(problem.detail || problem.title || t.login.errors.upstream_unavailable);
        } else {
          setLoadError(t.login.errors.upstream_unavailable);
        }
      } finally {
        setLoading(false);
        setRefreshing(false);
      }
    },
    [tenantId, entityId, router, loadSnapshot, applyDefaults, t.login.errors.upstream_unavailable],
  );

  useEffect(() => {
    if (!tenantId || !entityId) return;
    let active = true;
    loadSnapshot()
      .then(({ ws, rf, list }) => {
        if (!active) return;
        applyDefaults(ws, rf, list);
        setLoadError(null);
        setAccessDenied(false);
      })
      .catch((err) => {
        if (!active) return;
        const problem = err as Partial<ApiProblemError>;
        if (problem.status === 401) {
          router.replace("/login");
          return;
        }
        if (problem.status === 403 || problem.status === 404) {
          setAccessDenied(true);
          return;
        }
        setLoadError(problem.detail ?? t.login.errors.upstream_unavailable);
      })
      .finally(() => {
        if (active) setLoading(false);
      });
    return () => {
      active = false;
    };
  }, [tenantId, entityId, loadSnapshot, applyDefaults, router, t.login.errors.upstream_unavailable]);

  const perms = useMemo(() => new Set(workspace?.effectivePermissions ?? []), [workspace]);
  const canManage = perms.has("sales.manage");
  const canApprove = perms.has("sales.approve");
  const isReadOnly = !canManage && !canApprove;

  const orders = useMemo(() => ordersData?.items ?? [], [ordersData]);
  const queueOrders = useMemo(
    () => orders.filter((o) => Boolean(o.pendingApprovalRevisionId)),
    [orders],
  );

  const kpis = useMemo(() => {
    const approvedOrders = orders.filter((o) => o.status === "APPROVED");
    const approvedTotalValue = approvedOrders.reduce((s, o) => s + Number(o.currentGrandTotalAmount || 0), 0);
    const totalOrderedBaseQty = approvedOrders.reduce((s, o) => s + Number(o.currentOrderedBaseQuantity || 0), 0);
    return {
      approvedTotalValue,
      pendingCount: queueOrders.length,
      approvedCount: approvedOrders.length,
      totalOrderedBaseQty,
    };
  }, [orders, queueOrders]);

  const itemMap = useMemo(() => {
    const m = new Map<string, SalesOrdersReferenceDataResponse["items"][number]>();
    for (const i of refData?.items ?? []) m.set(i.itemId, i);
    return m;
  }, [refData]);

  const taxMap = useMemo(() => {
    const m = new Map<string, SalesOrdersReferenceDataResponse["outputTaxCodes"][number]>();
    for (const tx of refData?.outputTaxCodes ?? []) m.set(tx.taxCodeId, tx);
    return m;
  }, [refData]);

  const previewTotals = useMemo(() => {
    let subtotal = 0;
    let taxTotal = 0;
    let totalBaseQty = 0;
    for (const row of draftLines) {
      const qty = Number(row.quantity);
      const price = Number(row.unitPrice);
      const item = itemMap.get(row.itemId);
      const uom = item?.allowedUoms.find((u) => u.uomId === row.orderedUomId);
      const factor = Number(uom?.factorToBase ?? 1);
      if (Number.isFinite(qty) && qty > 0) {
        totalBaseQty += qty * factor;
        if (Number.isFinite(price) && price > 0) {
          const lineSub = Math.round(qty * price);
          subtotal += lineSub;
          const tax = row.taxCodeId ? taxMap.get(row.taxCodeId) : undefined;
          if (tax) {
            const dpp = Math.round(
              (lineSub * Number(tax.taxableBaseRatioNumerator)) / Number(tax.taxableBaseRatioDenominator),
            );
            taxTotal += Math.round((dpp * Number(tax.nominalRatePercent)) / 100);
          }
        }
      }
    }
    return { subtotal, taxTotal, grandTotal: subtotal + taxTotal, totalBaseQty };
  }, [draftLines, itemMap, taxMap]);

  useEffect(() => {
    if (loading || !openId || handledOpenRef.current === openId) return;
    if (!/^[0-9a-f]{8}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{12}$/i.test(openId)) return;
    handledOpenRef.current = openId;
    void fetchSalesOrderDetail(tenantId, entityId, openId)
      .then(setSelectedDetail)
      .catch((err) => setActionError(mapError(err)));
    // eslint-disable-next-line react-hooks/exhaustive-deps
  }, [loading, openId, tenantId, entityId]);

  useEffect(() => {
    if (loading || !refData || !assistantProposalParam) return;
    if (!/^[0-9a-f]{8}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{12}$/i.test(assistantProposalParam)) return;
    if (handledProposalRef.current === assistantProposalParam) return;
    handledProposalRef.current = assistantProposalParam;
    const proposalId = assistantProposalParam;
    let active = true;
    assistantApi(tenantId, entityId)
      .proposal(proposalId)
      .then((detail) => {
        if (!active) return;
        if (detail.status !== "PENDING") {
          setProposalReview({
            phase: "blocked",
            kind: detail.status === "CONFIRMED" ? "saved" : detail.status === "DISMISSED" ? "dismissed" : "unavailable",
            number: detail.resultRecordNumber,
            recordId: detail.resultRecordId,
          });
          return;
        }
        const payload = detail.proposed as ProposalPayload;
        const draft = payload.draft ?? {};
        const lines = draft.lines ?? [];
        const customerOk = draft.customerPartnerId && refData.customers.some((c) => c.partnerId === draft.customerPartnerId);
        if (customerOk) setCustomerId(draft.customerPartnerId!);
        const customerDefault = refData.customers.find((c) => c.partnerId === (customerOk ? draft.customerPartnerId : customerId))?.defaultPaymentTermsDays;
        setTermsDays(String(draft.paymentTermsDays ?? customerDefault ?? 0));
        if (draft.requestedDeliveryDate) setRequestedDate(draft.requestedDeliveryDate);
        if (draft.deliveryAddress) setDeliveryAddress(draft.deliveryAddress);
        if (draft.customerReference) setCustomerRef(draft.customerReference);
        if (draft.notes) setNotes(draft.notes);
        setOrderDate(todayJakartaDate);
        setEditingOrderId(null);
        setEditingRevisionId(null);
        setEditingRevNumber(1);
        const meta: ProposalLineMeta[] = [];
        setDraftLines(
          lines.map((line) => {
            const itemOk = line.itemId && refData.items.some((i) => i.itemId === line.itemId);
            const itemObj = itemOk ? refData.items.find((i) => i.itemId === line.itemId) : undefined;
            const uomOk =
              line.orderedUomId && itemObj?.allowedUoms.some((u) => u.uomId === line.orderedUomId)
                ? line.orderedUomId
                : itemObj
                  ? (itemObj.allowedUoms.find((u) => u.uomId === itemObj.defaultSalesUomId) ?? itemObj.allowedUoms[0])?.uomId ?? ""
                  : "";
            meta.push({
              printed: line.printed ?? {},
              flags: line.flags ?? [],
              candidates: line.itemCandidates ?? [],
            });
            return {
              lineageLineKey: null,
              itemId: itemOk ? line.itemId! : "",
              orderedUomId: uomOk ?? "",
              quantity: line.orderedQuantity ?? "",
              unitPrice: line.unitPrice ?? "",
              taxCodeId: "",
            };
          }),
        );
        if (lines.length === 0) setDraftLines([emptyDraftLine(refData)]);
        setProposalReview({ phase: "active", proposalId, fileName: detail.fileName, payload, lineMeta: meta });
        setActiveTab("editor");
      })
      .catch(() => {
        if (!active) return;
        setProposalReview({ phase: "blocked", kind: "unavailable" });
      });
    return () => {
      active = false;
    };
    // eslint-disable-next-line react-hooks/exhaustive-deps
  }, [loading, refData, assistantProposalParam, tenantId, entityId]);

  const openOrderDetail = async (salesOrderId: string) => {
    setActionError(null);
    try {
      const d = await fetchSalesOrderDetail(tenantId, entityId, salesOrderId);
      setSelectedDetail(d);
    } catch (err) {
      setActionError(mapError(err));
    }
  };

  const handleDetailUpdated = async (updated: SalesOrderDetailDto) => {
    setSelectedDetail(updated);
    await loadData(true);
  };

  const resetEditor = useCallback(() => {
    setEditingOrderId(null);
    setEditingRevisionId(null);
    setEditingRevNumber(1);
    setOrderDate(todayJakartaDate);
    setRequestedDate("");
    setCustomerRef("");
    setDeliveryAddress("");
    setChangeReason("");
    setNotes("");
    if (refData?.customers[0]) {
      setCustomerId(refData.customers[0].partnerId);
      setTermsDays(String(refData.customers[0].defaultPaymentTermsDays));
    }
    setDraftLines([emptyDraftLine(refData)]);
  }, [refData]);

  const beginEditDraft = (detail: SalesOrderDetailDto, rev: SalesOrderRevisionDto) => {
    setEditingOrderId(detail.salesOrderId);
    setEditingRevisionId(rev.revisionId);
    setEditingRevNumber(Number(rev.revisionNumber));
    setCustomerId(rev.customerPartnerId);
    setOrderDate(rev.orderDate);
    setRequestedDate(rev.requestedDeliveryDate ?? "");
    setTermsDays(String(rev.paymentTermsDays));
    setCustomerRef(rev.customerReference ?? "");
    setDeliveryAddress(rev.deliveryAddressSnapshot);
    setChangeReason(rev.changeReason ?? "");
    setNotes(rev.notes ?? "");
    setDraftLines(
      rev.lines.map((l) => ({
        lineageLineKey: l.lineageLineKey,
        itemId: l.itemId,
        orderedUomId: l.orderedUomId,
        quantity: String(l.orderedQuantity),
        unitPrice: String(l.unitPrice),
        taxCodeId: l.taxCodeId ?? "",
      })),
    );
    setActiveTab("editor");
  };

  useEffect(() => {
    if (proposalReview.phase === "active" && activeTab === "editor" && !noticeScrolledRef.current) {
      noticeScrolledRef.current = true;
      const id = window.setTimeout(() => noticeRef.current?.scrollIntoView({ block: "start", behavior: "smooth" }), 50);
      return () => window.clearTimeout(id);
    }
  }, [proposalReview.phase, activeTab]);

  const lineFlagMessage = (flag: string, printed: ProposalLineMeta["printed"]): string => {
    const printedText = printed.itemCode || printed.description
      ? [printed.itemCode, printed.description].filter(Boolean).join(" — ")
      : "";
    const template = am.lineFlags[flag as keyof typeof am.lineFlags];
    if (!template) return flag;
    return template
      .replaceAll("{printed}", printedText)
      .replaceAll("{unit}", printed.unit ?? "")
      .replaceAll("{quantity}", printed.quantity ?? "")
      .replaceAll("{unitPrice}", printed.unitPrice ?? "")
      .replaceAll("{amount}", printed.amount ?? "");
  };

  const handleSaveDraft = async (e: React.FormEvent) => {
    e.preventDefault();
    if (!customerId || !deliveryAddress.trim()) return;
    const mappedLines = draftLines.map((row) => ({
      lineageLineKey: row.lineageLineKey,
      itemId: row.itemId,
      orderedUomId: row.orderedUomId,
      orderedQuantity: Number(row.quantity),
      unitPrice: Number(row.unitPrice),
      discountAmount: 0,
      taxCodeId: row.taxCodeId || null,
      requestedDeliveryDate: requestedDate || null,
      lineDescription: null,
    }));

    setSavingDraft(true);
    setActionError(null);
    const activeProposal = proposalReview.phase === "active" && !proposalReview.decided ? proposalReview : null;
    try {
      if (activeProposal) {
        const body = {
          customerPartnerId: customerId,
          currencyCode: workspace?.entity.functionalCurrencyCode ?? "IDR",
          orderDate,
          requestedDeliveryDate: requestedDate || null,
          deliveryAddressSnapshot: deliveryAddress.trim(),
          paymentTermsDays: Number(termsDays || 0),
          customerReference: customerRef.trim() || null,
          creditLimitOverrideRequested: false,
          notes: notes.trim() || null,
          lines: mappedLines,
        };
        const confirmed = (await assistantApi(tenantId, entityId).confirmProposal(activeProposal.proposalId, body)) as SalesOrderDetailDto & {
          resultRecordId?: string;
          resultRecordNumber?: string;
        };
        askAtheraCtx?.updateProposal(activeProposal.proposalId, {
          status: "CONFIRMED",
          resultRecordNumber: confirmed.soNumber ?? confirmed.draftCode ?? confirmed.resultRecordNumber ?? null,
        });
        resetEditor();
        setProposalReview({ phase: "idle" });
        router.replace(`/w/${tenantId}/${entityId}/sales-orders`);
        setSelectedDetail(confirmed);
        setActiveTab("orders");
        await loadData(true);
        return;
      }
      const saved =
        editingOrderId && editingRevisionId
          ? await updateSalesOrderRevision(tenantId, entityId, editingOrderId, editingRevisionId, {
              customerPartnerId: customerId,
              orderDate,
              requestedDeliveryDate: requestedDate || null,
              deliveryAddressSnapshot: deliveryAddress.trim(),
              paymentTermsDays: Number(termsDays || 0),
              customerReference: customerRef.trim() || null,
              creditLimitOverrideRequested: false,
              changeReason: changeReason.trim() || null,
              notes: notes.trim() || null,
              lines: mappedLines,
            })
          : await createSalesOrder(tenantId, entityId, {
              customerPartnerId: customerId,
              currencyCode: workspace?.entity.functionalCurrencyCode ?? "IDR",
              orderDate,
              requestedDeliveryDate: requestedDate || null,
              deliveryAddressSnapshot: deliveryAddress.trim(),
              paymentTermsDays: Number(termsDays || 0),
              customerReference: customerRef.trim() || null,
              creditLimitOverrideRequested: false,
              notes: notes.trim() || null,
              lines: mappedLines,
            });

      resetEditor();
      setSelectedDetail(saved);
      setActiveTab("orders");
      await loadData(true);
    } catch (err) {
      const problem = err as Partial<ApiProblemError>;
      if (activeProposal && problem.status === 409 && problem.errorCode === "assistant_proposal_already_decided") {
        try {
          const detail = await assistantApi(tenantId, entityId).proposal(activeProposal.proposalId);
          setProposalReview({
            ...activeProposal,
            decided: {
              kind: detail.status === "CONFIRMED" ? "saved" : "dismissed",
              number: detail.resultRecordNumber,
              recordId: detail.resultRecordId,
            },
          });
          askAtheraCtx?.updateProposal(activeProposal.proposalId, {
            status: detail.status,
            resultRecordNumber: detail.resultRecordNumber,
          });
        } catch {
          setProposalReview({ ...activeProposal, decided: { kind: "unavailable" } });
        }
        return;
      }
      setActionError(mapError(err));
    } finally {
      setSavingDraft(false);
    }
  };

  if (loading) {
    return (
      <div className="space-y-4">
        <div className="rounded-md border border-hairline bg-surface p-6">
          <div className="h-5 w-64 animate-pulse rounded-xs bg-hover" />
          <div className="mt-3 h-4 w-96 animate-pulse rounded-xs bg-hover" />
        </div>
      </div>
    );
  }

  if (accessDenied) {
    return (
      <div className="mx-auto max-w-3xl">
        <div
          role="alert"
          className="rounded-md border border-hairline bg-surface p-6"
        >
          <div className="flex items-start gap-2.5">
            <AlertCircle className="mt-0.5 h-5 w-5 shrink-0 text-danger" strokeWidth={1.75} aria-hidden="true" />
            <div>
              <h1 className="text-base font-semibold text-ink">{t.entitySheet.forbiddenTitle}</h1>
              <p className="mt-1 text-sm text-pebble">{t.entitySheet.forbiddenBody}</p>
              <Link
                href={`/w/${tenantId}/${entityId}`}
                className="mt-4 inline-flex min-h-10 items-center gap-1.5 rounded-sm bg-ink px-4 text-xs font-semibold text-canvas hover:bg-inkline"
              >
                <ArrowLeft className="h-4 w-4" strokeWidth={1.75} aria-hidden="true" />
                <span>{st.backToOverview}</span>
              </Link>
            </div>
          </div>
        </div>
      </div>
    );
  }

  if (loadError || !workspace || !refData || !ordersData) {
    return (
      <div className="mx-auto max-w-3xl">
        <div
          role="alert"
          className="rounded-md border border-hairline bg-surface p-6"
        >
          <h1 className="text-base font-semibold text-ink">{st.pageTitle}</h1>
          <p className="mt-1 text-sm text-pebble">{loadError ?? t.login.errors.upstream_unavailable}</p>
          <button
            type="button"
            onClick={() => loadData(false)}
            className="mt-4 inline-flex min-h-10 items-center gap-1.5 rounded-sm bg-ink px-4 text-xs font-semibold text-canvas hover:bg-inkline"
          >
            <RefreshCw className="h-4 w-4" strokeWidth={1.75} aria-hidden="true" />
            <span>{st.refreshButton}</span>
          </button>
        </div>
      </div>
    );
  }

  return (
    <div className="space-y-5">
      {proposalReview.phase === "blocked" ? (
        <div role="status" className="rounded-md border border-hairline bg-surface px-4 py-3 text-sm text-ink">
          {proposalReview.kind === "saved" ? (
            <>
              {proposalReview.recordId ? (
                <Link
                  href={`/w/${tenantId}/${entityId}/sales-orders?open=${proposalReview.recordId}`}
                  className="font-medium text-cobalt-deep underline underline-offset-2 hover:text-cobalt"
                >
                  {am.alreadySaved.replaceAll("{number}", proposalReview.number ?? "")}
                </Link>
              ) : (
                am.alreadySaved.replaceAll("{number}", proposalReview.number ?? "")
              )}
            </>
          ) : proposalReview.kind === "dismissed" ? (
            am.alreadyDismissed
          ) : (
            am.proposalUnavailable
          )}
        </div>
      ) : null}
      {proposalReview.phase === "active" && proposalReview.decided ? (
        <div role="status" className="rounded-md border border-hairline bg-surface px-4 py-3 text-sm text-ink">
          {proposalReview.decided.kind === "saved" ? (
            proposalReview.decided.recordId ? (
              <Link
                href={`/w/${tenantId}/${entityId}/sales-orders?open=${proposalReview.decided.recordId}`}
                className="font-medium text-cobalt-deep underline underline-offset-2 hover:text-cobalt"
              >
                {am.alreadySaved.replaceAll("{number}", proposalReview.decided.number ?? "")}
              </Link>
            ) : (
              am.alreadySaved.replaceAll("{number}", proposalReview.decided.number ?? "")
            )
          ) : proposalReview.decided.kind === "dismissed" ? (
            am.alreadyDismissed
          ) : (
            am.proposalUnavailable
          )}
        </div>
      ) : null}
      {/* Header */}
      <header className="flex flex-wrap items-start justify-between gap-3">
        <div>
          <h1 className="font-display text-2xl font-medium tracking-[-0.02em] text-ink">{st.pageTitle}</h1>
          <p className="mt-1 max-w-3xl text-sm text-pebble">{st.lead}</p>
          <div className="mt-2 font-code text-xs tabular-nums text-pebble">
            {workspace.entity.name} · {workspace.entity.functionalCurrencyCode} ·{" "}
            {formatJakartaDateTime(workspace.serverTimestampUtc, locale)}
          </div>
        </div>
        <div className="flex flex-wrap items-center gap-2">
          <Link
            href={`/w/${tenantId}/${entityId}`}
            className="inline-flex min-h-9 items-center gap-1.5 rounded-sm border border-hairline bg-surface px-3 text-xs font-medium text-ink hover:bg-hover"
          >
            <ArrowLeft className="h-3.5 w-3.5" strokeWidth={1.75} aria-hidden="true" />
            <span>{st.backToOverview}</span>
          </Link>
          <button
            type="button"
            id="so-refresh-btn"
            onClick={() => loadData(true)}
            disabled={refreshing}
            className="inline-flex min-h-9 items-center gap-1.5 rounded-sm border border-hairline bg-surface px-3 text-xs font-medium text-ink hover:bg-hover disabled:opacity-60"
          >
            <RefreshCw className={`h-3.5 w-3.5 ${refreshing ? "animate-spin" : ""}`} strokeWidth={1.75} aria-hidden="true" />
            <span>{st.refreshButton}</span>
          </button>
        </div>
      </header>

      {/* Read-only banner */}
      {isReadOnly ? (
        <div
          id="so-readonly-banner"
          role="status"
          className="flex items-start gap-2 rounded-sm bg-warn-wash px-3.5 py-3 text-xs text-warn"
        >
          <Eye className="mt-0.5 h-4 w-4 shrink-0" strokeWidth={1.75} aria-hidden="true" />
          <span>{st.readOnlyBanner}</span>
        </div>
      ) : null}

      {/* OD-09 & OD-02 Governance Strip */}
      <section className="overflow-hidden rounded-md border border-hairline bg-surface">
        <div className="flex flex-wrap items-center justify-between gap-2 bg-warn-wash px-4 py-2.5 text-xs text-warn md:flex-nowrap">
          <div className="flex items-start gap-2">
            <ShieldCheck className="mt-0.5 h-4 w-4 shrink-0" strokeWidth={1.75} aria-hidden="true" />
            <span>{st.od09PolicyBanner}</span>
          </div>
          <button
            type="button"
            id="so-policy-toggle"
            aria-expanded={policyOpen}
            onClick={() => setPolicyOpen((v) => !v)}
            className="inline-flex min-h-9 shrink-0 items-center gap-1 whitespace-nowrap rounded-sm border border-hairline bg-surface px-2.5 text-xs font-medium text-ink hover:bg-hover"
          >
            <span>{policyOpen ? st.policyToggleHide : st.policyToggleShow}</span>
            {policyOpen ? (
              <ChevronUp className="h-3.5 w-3.5" strokeWidth={1.75} aria-hidden="true" />
            ) : (
              <ChevronDown className="h-3.5 w-3.5" strokeWidth={1.75} aria-hidden="true" />
            )}
          </button>
        </div>

        {policyOpen ? (
          <div className="grid grid-cols-1 divide-y divide-hairline border-t border-hairline md:grid-cols-4 md:divide-x md:divide-y-0">
            <div className="p-3">
              <div className="text-xs font-semibold text-ink">{st.policyCards.rule1Title}</div>
              <p className="mt-1 text-xs leading-relaxed text-pebble">{st.policyCards.rule1Body}</p>
            </div>
            <div className="p-3">
              <div className="text-xs font-semibold text-ink">{st.policyCards.rule2Title}</div>
              <p className="mt-1 text-xs leading-relaxed text-pebble">{st.policyCards.rule2Body}</p>
            </div>
            <div className="p-3">
              <div className="text-xs font-semibold text-ink">{st.policyCards.rule3Title}</div>
              <p className="mt-1 text-xs leading-relaxed text-pebble">{st.policyCards.rule3Body}</p>
            </div>
            <div className="p-3">
              <div className="text-xs font-semibold text-ink">{st.policyCards.rule4Title}</div>
              <p className="mt-1 text-xs leading-relaxed text-pebble">{st.policyCards.rule4Body}</p>
            </div>
          </div>
        ) : null}
      </section>

      {/* 4-Metric Hairline KPI Strip */}
      <section
        aria-label={st.statsAriaLabel}
        className="grid grid-cols-1 divide-y divide-hairline overflow-hidden rounded-md border border-hairline bg-surface md:grid-cols-4 md:divide-x md:divide-y-0"
      >
        <div className="p-3.5">
          <div className="text-xs font-medium text-pebble">{st.stats.approvedTotalValue}</div>
          <div className="mt-1 font-code text-base font-semibold tabular-nums text-ink">
            {formatIdr(kpis.approvedTotalValue)}
          </div>
        </div>
        <div className="p-3.5">
          <div className="text-xs font-medium text-pebble">{st.stats.pendingApprovalCount}</div>
          <div className="mt-1 font-code text-base font-semibold tabular-nums text-ink">
            {kpis.pendingCount}
          </div>
        </div>
        <div className="p-3.5">
          <div className="text-xs font-medium text-pebble">{st.stats.approvedCount}</div>
          <div className="mt-1 font-code text-base font-semibold tabular-nums text-ink">
            {kpis.approvedCount}
          </div>
        </div>
        <div className="p-3.5">
          <div className="text-xs font-medium text-pebble">{st.stats.totalOrderedBaseQty}</div>
          <div className="mt-1 font-code text-base font-semibold tabular-nums text-ink">
            {kpis.totalOrderedBaseQty}
          </div>
        </div>
      </section>

      {actionError ? (
        <div
          id="so-action-error"
          role="alert"
          className="flex items-start gap-2 rounded-sm bg-danger-wash px-3.5 py-3 text-xs text-danger"
        >
          <AlertCircle className="mt-0.5 h-4 w-4 shrink-0" strokeWidth={1.75} aria-hidden="true" />
          <span>{actionError}</span>
        </div>
      ) : null}

      {/* Detail Sheet */}
      {selectedDetail ? (
        <SalesOrderDetailSheet
          key={selectedDetail.salesOrderId}
          tenantId={tenantId}
          entityId={entityId}
          detail={selectedDetail}
          currentUserId={user.userId}
          canManage={canManage}
          canApprove={canApprove}
          onClose={() => setSelectedDetail(null)}
          onUpdated={handleDetailUpdated}
          onEditDraft={beginEditDraft}
          mapError={mapError}
        />
      ) : null}

      {/* Tabs & Primary CTA */}
      <div className="space-y-2">
        <div role="tablist" aria-label={st.tabListLabel} className="flex flex-wrap items-center gap-x-5 border-b border-hairline">
          <button
            type="button"
            role="tab"
            id="so-tab-orders"
            aria-selected={activeTab === "orders"}
            aria-controls="so-panel-orders"
            onClick={() => setActiveTab("orders")}
            className={`-mb-px min-h-10 px-1 text-[13px] font-semibold ${
              activeTab === "orders"
                ? "border-b-2 border-cobalt text-ink"
                : "border-b-2 border-transparent text-pebble hover:text-ink"
            }`}
          >
            {st.tabs.orders}
          </button>
          {canManage ? (
          <button
            type="button"
            role="tab"
            id="so-tab-editor"
            aria-selected={activeTab === "editor"}
            aria-controls="so-panel-editor"
            onClick={() => setActiveTab("editor")}
            className={`-mb-px min-h-10 px-1 text-[13px] font-semibold ${
              activeTab === "editor"
                ? "border-b-2 border-cobalt text-ink"
                : "border-b-2 border-transparent text-pebble hover:text-ink"
            }`}
          >
            {st.tabs.editor}
          </button>
          ) : null}
          <button
            type="button"
            role="tab"
            id="so-tab-queue"
            aria-selected={activeTab === "queue"}
            aria-controls="so-panel-queue"
            onClick={() => setActiveTab("queue")}
            className={`-mb-px min-h-10 px-1 text-[13px] font-semibold ${
              activeTab === "queue"
                ? "border-b-2 border-cobalt text-ink"
                : "border-b-2 border-transparent text-pebble hover:text-ink"
            }`}
          >
            {st.tabs.queue} ({queueOrders.length})
          </button>
        </div>

        {canManage && activeTab === "orders" ? (
          <div className="flex justify-end">
            <button
              type="button"
              id="so-new-draft-btn"
              onClick={() => {
                resetEditor();
                setActiveTab("editor");
              }}
              className="inline-flex min-h-9 items-center gap-1.5 whitespace-nowrap rounded-sm bg-ink px-3 text-xs font-semibold text-canvas hover:bg-inkline"
            >
              <Plus className="h-3.5 w-3.5" strokeWidth={1.75} aria-hidden="true" />
              <span>{st.composer.newDraftCta}</span>
            </button>
          </div>
        ) : null}
      </div>

      {/* TAB 1: ORDERS LEDGER */}
      {activeTab === "orders" ? (
        <div id="so-panel-orders" role="tabpanel" aria-labelledby="so-tab-orders" className="space-y-4">
          <div className="flex flex-wrap items-center gap-3 rounded-md border border-hairline bg-surface p-3">
            <input
              id="so-search-input"
              type="search"
              value={searchFilter}
              placeholder={st.tables.searchPlaceholder}
              onChange={(e) => setSearchFilter(e.target.value)}
              className="min-h-10 min-w-[220px] flex-1 rounded-sm border border-control bg-surface px-3 text-sm text-ink"
            />
            <select
              id="so-status-filter"
              value={statusFilter}
              onChange={(e) => setStatusFilter(e.target.value)}
              className="min-h-10 rounded-sm border border-control bg-surface px-3 text-sm text-ink"
            >
              <option value="">{st.tables.statusFilterAll}</option>
              <option value="DRAFT">{st.statusLabels.DRAFT}</option>
              <option value="PENDING_APPROVAL">{st.statusLabels.PENDING_APPROVAL}</option>
              <option value="APPROVED">{st.statusLabels.APPROVED}</option>
              <option value="CLOSED">{st.statusLabels.CLOSED}</option>
              <option value="CANCELLED">{st.statusLabels.CANCELLED}</option>
            </select>
          </div>

          <section className="overflow-hidden rounded-md border border-hairline bg-surface">
            <div className="border-b border-hairline bg-hover px-4 py-2.5 text-xs font-semibold text-ink">
              {st.tables.ordersTitle}
            </div>
            {orders.length === 0 ? (
              <p className="p-6 text-center text-xs text-pebble">{st.tables.emptyOrders}</p>
            ) : (
              <div className="md:overflow-x-auto">
                <table id="so-orders-table" className="w-full border-collapse text-left text-xs">
                  <thead className="hidden border-b border-hairline font-semibold text-xs text-pebble md:table-header-group">
                    <tr>
                      <th scope="col" className="py-2 md:pl-4 md:pr-2">{st.tables.colOrderDoc}</th>
                      <th scope="col" className="py-2 md:px-2">{st.tables.colCustomerRef}</th>
                      <th scope="col" className="py-2 md:px-2">{st.tables.colDatesTerms}</th>
                      <th scope="col" className="py-2 md:px-2 text-right">{st.tables.colRevisionAmount}</th>
                      <th scope="col" className="py-2 md:px-2">{st.tables.colStatus}</th>
                      <th scope="col" className="py-2 md:pl-2 md:pr-4 text-right">{st.tables.colAction}</th>
                    </tr>
                  </thead>
                  <tbody className="divide-y divide-hairline">
                    {orders.map((so) => (
                      <tr key={so.salesOrderId} className="block p-3 md:table-row md:p-0">
                        <td className="block py-1 md:table-cell md:py-2.5 md:pl-4 md:pr-2">
                          <span className="block font-medium text-pebble md:hidden">{st.tables.colOrderDoc}</span>
                          <div className="font-code font-semibold tabular-nums text-ink">
                            {so.soNumber ?? so.draftCode}
                          </div>
                          <div className="font-code text-xs tabular-nums text-pebble">
                            {so.orderDate}
                          </div>
                        </td>
                        <td className="block py-1 md:table-cell md:py-2.5 md:px-2">
                          <span className="block font-medium text-pebble md:hidden">{st.tables.colCustomerRef}</span>
                          <div className="font-medium text-ink">
                            <span className="font-code">{so.customerCode}</span> · {so.customerName}
                          </div>
                          <div className="text-xs text-pebble">{so.deliveryAddressSnapshot}</div>
                        </td>
                        <td className="block py-1 md:table-cell md:py-2.5 md:px-2">
                          <span className="block font-medium text-pebble md:hidden">{st.tables.colDatesTerms}</span>
                          <div className="font-code tabular-nums text-ink">
                            {so.requestedDeliveryDate ?? "—"}
                          </div>
                          <div className="text-xs text-pebble">
                            <span className="font-code tabular-nums">{so.paymentTermsDays}</span> {st.detail.termsSuffix}
                            {so.customerReference ? (
                              <span>
                                {" · "}
                                <span className="font-code">{so.customerReference}</span>
                              </span>
                            ) : null}
                          </div>
                        </td>
                        <td className="block py-1 md:table-cell md:py-2.5 md:px-2 md:text-right">
                          <span className="block font-medium text-pebble md:hidden">{st.tables.colRevisionAmount}</span>
                          <div className="font-code font-semibold tabular-nums text-ink">
                            {formatIdr(so.currentGrandTotalAmount)}
                          </div>
                          <div className="text-xs text-pebble">
                            <span>
                              {st.tables.revPrefix}{" "}
                              <span className="font-code tabular-nums">
                                {Number(so.currentApprovedRevisionNumber) > 0
                                  ? so.currentApprovedRevisionNumber
                                  : so.latestRevisionNumber}
                              </span>{" "}
                              · {st.tables.baseQtyShort}{" "}
                              <span className="font-code tabular-nums">{so.currentOrderedBaseQuantity}</span>
                            </span>
                          </div>
                        </td>
                        <td className="block py-1 md:table-cell md:py-2.5 md:px-2">
                          <span className="block font-medium text-pebble md:hidden">{st.tables.colStatus}</span>
                          <div className="flex flex-wrap items-center gap-1.5">
                            <SalesStatusBadge status={so.status} label={st.statusLabels[so.status] ?? so.status} />
                            {so.hasOpenRevision && so.status === "APPROVED" ? (
                              <span className="rounded-sm bg-warn-wash px-1.5 py-0.5 text-xs font-medium text-warn">
                                {st.tables.revPrefix} {so.latestRevisionNumber} · {st.tables.openRevTag}
                              </span>
                            ) : null}
                          </div>
                          <div className="mt-0.5 text-xs text-pebble">
                            {st.fulfillmentLabels[so.fulfillmentProgress] ?? so.fulfillmentProgress}
                          </div>
                        </td>
                        <td className="block py-1 md:table-cell md:py-2.5 md:pl-2 md:pr-4 md:text-right">
                          <span className="block font-medium text-pebble md:hidden">{st.tables.colAction}</span>
                          <button
                            type="button"
                            data-testid={`open-so-${so.soNumber ?? so.draftCode}`}
                            onClick={() => openOrderDetail(so.salesOrderId)}
                            className="inline-flex min-h-9 items-center gap-1 whitespace-nowrap rounded-sm border border-hairline bg-surface px-2.5 text-xs font-medium text-ink hover:bg-hover"
                          >
                            <Eye className="h-3.5 w-3.5" strokeWidth={1.75} aria-hidden="true" />
                            <span>{st.tables.detailCta}</span>
                          </button>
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

      {/* TAB 2: ORDER & REVISION EDITOR */}
      {activeTab === "editor" ? (
        <div id="so-panel-editor" role="tabpanel" aria-labelledby="so-tab-editor">
          {proposalReview.phase === "active" ? (
            <div ref={noticeRef} className="mb-4">
              <ProposalReviewNotice
                tenantId={tenantId}
                entityId={entityId}
                fileName={proposalReview.fileName}
                payload={proposalReview.payload}
              />
            </div>
          ) : null}
          {!canManage ? (
            <div className="rounded-md border border-hairline bg-surface p-6 text-xs text-pebble">
              {st.readOnlyBanner}
            </div>
          ) : refData.customers.length === 0 || refData.items.length === 0 ? (
            <div className="rounded-md border border-hairline bg-surface p-6 text-xs text-pebble">
              {st.composer.noEligibleMaster}
            </div>
          ) : (
            <section className="overflow-hidden rounded-md border border-hairline bg-surface">
              <div className="border-b border-hairline bg-hover px-4 py-2.5 text-xs font-semibold text-ink">
                {editingOrderId
                  ? editingRevNumber > 1
                    ? `${st.composer.titleEditAmendment} (${st.tables.revPrefix} ${editingRevNumber})`
                    : st.composer.titleEditDraft
                  : st.composer.titleCreate}
              </div>

              <form onSubmit={handleSaveDraft} className="space-y-4 p-4">
                <div className="grid grid-cols-1 gap-3 md:grid-cols-3">
                  <label className="block space-y-1">
                    <span className="block text-xs font-medium text-pebble">{st.composer.customerLabel}</span>
                    <select
                      id="so-ed-customer"
                      value={customerId}
                      onChange={(e) => {
                        const cid = e.target.value;
                        setCustomerId(cid);
                        const match = refData.customers.find((c) => c.partnerId === cid);
                        if (match) setTermsDays(String(match.defaultPaymentTermsDays));
                      }}
                      className="min-h-10 w-full rounded-sm border border-control bg-surface px-3 text-sm text-ink"
                    >
                      {refData.customers.map((c) => (
                        <option key={c.partnerId} value={c.partnerId}>
                          {c.partnerCode} · {c.displayName}
                        </option>
                      ))}
                    </select>
                  </label>
                  <label className="block space-y-1">
                    <span className="block text-xs font-medium text-pebble">{st.composer.orderDateLabel}</span>
                    <input
                      id="so-ed-order-date"
                      type="date"
                      required
                      value={orderDate}
                      onChange={(e) => setOrderDate(e.target.value)}
                      className="font-code min-h-10 w-full rounded-sm border border-control bg-surface px-3 text-sm tabular-nums text-ink"
                    />
                  </label>
                  <label className="block space-y-1">
                    <span className="block text-xs font-medium text-pebble">{st.composer.requestedDateLabel}</span>
                    <input
                      id="so-ed-req-date"
                      type="date"
                      value={requestedDate}
                      onChange={(e) => setRequestedDate(e.target.value)}
                      className="font-code min-h-10 w-full rounded-sm border border-control bg-surface px-3 text-sm tabular-nums text-ink"
                    />
                  </label>
                </div>

                <div className="grid grid-cols-1 gap-3 md:grid-cols-3">
                  <label className="block space-y-1">
                    <span className="block text-xs font-medium text-pebble">{st.composer.termsDaysLabel}</span>
                    <input
                      id="so-ed-terms"
                      type="number"
                      min="0"
                      max="365"
                      required
                      value={termsDays}
                      onChange={(e) => setTermsDays(e.target.value)}
                      className="font-code min-h-10 w-full rounded-sm border border-control bg-surface px-3 text-sm tabular-nums text-ink"
                    />
                  </label>
                  <label className="block space-y-1">
                    <span className="block text-xs font-medium text-pebble">{st.composer.customerRefLabel}</span>
                    <input
                      id="so-ed-cust-ref"
                      type="text"
                      value={customerRef}
                      placeholder={st.composer.customerRefPlaceholder}
                      onChange={(e) => setCustomerRef(e.target.value)}
                      className="font-code min-h-10 w-full rounded-sm border border-control bg-surface px-3 text-sm text-ink"
                    />
                  </label>
                  <label className="block space-y-1">
                    <span className="block text-xs font-medium text-pebble">{st.composer.deliveryAddressLabel}</span>
                    <input
                      id="so-ed-address"
                      type="text"
                      required
                      value={deliveryAddress}
                      placeholder={st.composer.deliveryAddressPlaceholder}
                      onChange={(e) => setDeliveryAddress(e.target.value)}
                      className="min-h-10 w-full rounded-sm border border-control bg-surface px-3 text-sm text-ink"
                    />
                  </label>
                </div>

                <div className="grid grid-cols-1 gap-3 md:grid-cols-2">
                  {editingRevNumber > 1 ? (
                    <label className="block space-y-1">
                      <span className="block text-xs font-medium text-pebble">{st.composer.changeReasonLabel}</span>
                      <input
                        id="so-ed-change-reason"
                        type="text"
                        value={changeReason}
                        placeholder={st.composer.changeReasonPlaceholder}
                        onChange={(e) => setChangeReason(e.target.value)}
                        className="min-h-10 w-full rounded-sm border border-control bg-surface px-3 text-sm text-ink"
                      />
                    </label>
                  ) : null}
                  <label className="block space-y-1">
                    <span className="block text-xs font-medium text-pebble">{st.composer.notesLabel}</span>
                    <input
                      id="so-ed-notes"
                      type="text"
                      value={notes}
                      placeholder={st.composer.notesPlaceholder}
                      onChange={(e) => setNotes(e.target.value)}
                      className="min-h-10 w-full rounded-sm border border-control bg-surface px-3 text-sm text-ink"
                    />
                  </label>
                </div>

                {/* Lines Table Editor */}
                <div className="space-y-2 border-t border-hairline pt-3">
                  <div className="flex flex-wrap items-center justify-between gap-2">
                    <h3 className="text-xs font-semibold text-ink">{st.composer.linesTitle}</h3>
                    <button
                      type="button"
                      id="so-add-line-btn"
                      onClick={() => setDraftLines((prev) => [...prev, emptyDraftLine(refData)])}
                      className="inline-flex min-h-9 items-center gap-1 whitespace-nowrap rounded-sm border border-hairline bg-surface px-2.5 text-xs font-medium text-ink hover:bg-hover"
                    >
                      <Plus className="h-3.5 w-3.5" strokeWidth={1.75} aria-hidden="true" />
                      <span>{st.composer.addLineBtn}</span>
                    </button>
                  </div>

                  <div className="space-y-2.5 @container">
                    {draftLines.map((row, idx) => {
                      const itemObj = itemMap.get(row.itemId);
                      const uomOpts = itemObj?.allowedUoms ?? [];
                      const avail = itemObj?.stockAvailability;
                      return (
                        <div
                          key={`line-${idx}`}
                          className="grid grid-cols-1 gap-2 rounded-sm border border-hairline bg-hover p-3 @2xl:grid-cols-[8.5rem_6rem_8rem_minmax(13.5rem,1fr)] @4xl:grid-cols-[minmax(0,1fr)_8.5rem_6rem_8rem_13.5rem]"
                        >
                          <label className="block space-y-1 @2xl:col-span-full @4xl:col-span-1">
                            <span className="block text-xs font-medium text-pebble">{st.composer.colItem}</span>
                            <select
                              id={`so-line-item-${idx}`}
                              value={row.itemId}
                              title={itemObj ? `${itemObj.itemCode} · ${itemObj.name}` : undefined}
                              onChange={(e) => {
                                const nextItemId = e.target.value;
                                const nextItem = itemMap.get(nextItemId);
                                const nextUom =
                                  nextItem?.allowedUoms.find((u) => u.uomId === nextItem.defaultSalesUomId) ??
                                  nextItem?.allowedUoms[0];
                                setDraftLines((prev) =>
                                  prev.map((l, i) =>
                                    i === idx
                                      ? { ...l, itemId: nextItemId, orderedUomId: nextUom?.uomId ?? "" }
                                      : l,
                                  ),
                                );
                              }}
                              className="min-h-10 w-full rounded-sm border border-control bg-surface px-3 text-sm text-ink"
                            >
                              {row.itemId === "" ? <option value="" /> : null}
                              {refData.items.map((it) => (
                                <option key={it.itemId} value={it.itemId}>
                                  {it.itemCode} · {it.name}
                                </option>
                              ))}
                            </select>
                            {avail ? (
                              <div className="text-xs text-pebble">
                                <span className="font-code tabular-nums">{avail.totalValuedOnHandBaseQuantity}</span>
                                <span> {st.composer.stockOnHandPrefix} · </span>
                                <span className="font-code font-semibold tabular-nums text-ok">{avail.availableBaseQuantity}</span>
                                <span> {st.composer.stockAvailablePrefix}</span>
                              </div>
                            ) : null}
                          </label>

                          <label className="block space-y-1">
                            <span className="block text-xs font-medium text-pebble">{st.composer.colUom}</span>
                            <select
                              id={`so-line-uom-${idx}`}
                              value={row.orderedUomId}
                              onChange={(e) =>
                                setDraftLines((prev) =>
                                  prev.map((l, i) => (i === idx ? { ...l, orderedUomId: e.target.value } : l)),
                                )
                              }
                              className="min-h-10 w-full rounded-sm border border-control bg-surface px-3 text-sm text-ink"
                            >
                              {uomOpts.map((u) => (
                                <option key={u.uomId} value={u.uomId}>
                                  {u.uomCode} (×{u.factorToBase})
                                </option>
                              ))}
                            </select>
                          </label>

                          <label className="block space-y-1">
                            <span className="block text-xs font-medium text-pebble">{st.composer.colQty}</span>
                            <input
                              id={`so-line-qty-${idx}`}
                              type="number"
                              step="0.001"
                              min="0.001"
                              required
                              value={row.quantity}
                              placeholder="10"
                              onChange={(e) =>
                                setDraftLines((prev) =>
                                  prev.map((l, i) => (i === idx ? { ...l, quantity: e.target.value } : l)),
                                )
                              }
                              className="font-code min-h-10 w-full rounded-sm border border-control bg-surface px-3 text-sm tabular-nums text-ink"
                            />
                          </label>

                          <label className="block space-y-1">
                            <span className="block text-xs font-medium text-pebble">{st.composer.colPrice}</span>
                            <input
                              id={`so-line-price-${idx}`}
                              type="number"
                              step="1"
                              min="1"
                              required
                              value={row.unitPrice}
                              placeholder="95000"
                              onChange={(e) =>
                                setDraftLines((prev) =>
                                  prev.map((l, i) => (i === idx ? { ...l, unitPrice: e.target.value } : l)),
                                )
                              }
                              className="font-code min-h-10 w-full rounded-sm border border-control bg-surface px-3 text-sm tabular-nums text-ink"
                            />
                          </label>

                          <div className="flex items-end gap-1.5 self-start">
                            <label className="block flex-1 space-y-1">
                              <span className="block text-xs font-medium text-pebble">{st.composer.colTax}</span>
                              <select
                                id={`so-line-tax-${idx}`}
                                value={row.taxCodeId}
                                onChange={(e) =>
                                  setDraftLines((prev) =>
                                    prev.map((l, i) => (i === idx ? { ...l, taxCodeId: e.target.value } : l)),
                                  )
                                }
                                className="min-h-10 w-full rounded-sm border border-control bg-surface px-3 text-sm text-ink"
                              >
                                <option value="">{st.composer.noTaxOption}</option>
                                {refData.outputTaxCodes.map((tc) => (
                                  <option key={tc.taxCodeId} value={tc.taxCodeId}>
                                    {tc.code} ({tc.nominalRatePercent}%)
                                  </option>
                                ))}
                              </select>
                            </label>
                            {draftLines.length > 1 ? (
                              <button
                                type="button"
                                aria-label={st.composer.removeLineBtn}
                                onClick={() => setDraftLines((prev) => prev.filter((_, i) => i !== idx))}
                                className="inline-flex h-10 w-10 shrink-0 items-center justify-center rounded-sm border border-hairline bg-surface text-danger hover:bg-danger-wash"
                              >
                                <Trash2 className="h-3.5 w-3.5" strokeWidth={1.75} aria-hidden="true" />
                              </button>
                            ) : null}
                          </div>
                          {proposalReview.phase === "active" && proposalReview.lineMeta[idx] && proposalReview.lineMeta[idx].flags.length > 0 ? (
                            <div className="space-y-1 @2xl:col-span-full">
                              {proposalReview.lineMeta[idx].flags.map((flag) => (
                                <p key={flag} className="flex items-start gap-1.5 text-xs text-warn">
                                  <AlertCircle className="mt-px h-4 w-4 shrink-0" strokeWidth={1.75} aria-hidden="true" />
                                  <span>{lineFlagMessage(flag, proposalReview.lineMeta[idx].printed)}</span>
                                </p>
                              ))}
                              {proposalReview.lineMeta[idx].candidates.length > 0 ? (
                                <div className="flex flex-wrap items-center gap-1.5">
                                  <span className="text-xs font-medium text-pebble">{am.candidatesLabel}</span>
                                  {proposalReview.lineMeta[idx].candidates.map((candidate) => (
                                    <button
                                      key={candidate.itemId}
                                      type="button"
                                      onClick={() => {
                                        const nextItem = itemMap.get(candidate.itemId);
                                        const nextUom =
                                          nextItem?.allowedUoms.find((u) => u.uomId === nextItem.defaultSalesUomId) ??
                                          nextItem?.allowedUoms[0];
                                        setDraftLines((prev) =>
                                          prev.map((l, i) =>
                                            i === idx
                                              ? { ...l, itemId: candidate.itemId, orderedUomId: nextUom?.uomId ?? l.orderedUomId }
                                              : l,
                                          ),
                                        );
                                      }}
                                      className="rounded-sm border border-hairline bg-surface px-2 py-1 text-xs font-medium text-ink hover:bg-hover"
                                    >
                                      {candidate.itemCode ?? ""} — {candidate.name ?? ""}
                                    </button>
                                  ))}
                                </div>
                              ) : null}
                            </div>
                          ) : null}
                        </div>
                      );
                    })}
                  </div>
                </div>

                {/* Live Totals Strip + Submit */}
                <div className="grid grid-cols-1 divide-y divide-hairline overflow-hidden rounded-sm border border-hairline bg-hover md:grid-cols-4 md:divide-x md:divide-y-0">
                  <div className="p-2.5">
                    <div className="text-xs text-pebble">{st.composer.totalBaseQtyLabel}</div>
                    <div className="font-code text-xs font-semibold tabular-nums text-ink">{previewTotals.totalBaseQty}</div>
                  </div>
                  <div className="p-2.5">
                    <div className="text-xs text-pebble">{st.composer.subtotalLabel}</div>
                    <div className="font-code text-xs font-semibold tabular-nums text-ink">{formatIdr(previewTotals.subtotal)}</div>
                  </div>
                  <div className="p-2.5">
                    <div className="text-xs text-pebble">{st.composer.taxTotalLabel}</div>
                    <div className="font-code text-xs font-semibold tabular-nums text-ink">{formatIdr(previewTotals.taxTotal)}</div>
                  </div>
                  <div className="p-2.5">
                    <div className="text-xs text-pebble">{st.composer.grandTotalLabel}</div>
                    <div className="font-code text-sm font-semibold tabular-nums text-ink">{formatIdr(previewTotals.grandTotal)}</div>
                  </div>
                </div>

                <div className="flex flex-wrap items-center justify-between gap-2 border-t border-hairline pt-3 text-xs text-pebble">
                  <span>{st.composer.od09BannerNote}</span>
                  <div className="flex flex-wrap items-center gap-2">
                    <button
                      type="button"
                      onClick={() => {
                        resetEditor();
                        setActiveTab("orders");
                      }}
                      className="inline-flex min-h-10 items-center whitespace-nowrap rounded-sm border border-hairline bg-surface px-3.5 text-xs font-medium text-ink hover:bg-hover"
                    >
                      {st.composer.resetEditorBtn}
                    </button>
                    <button
                      type="submit"
                      id="so-save-draft-btn"
                      disabled={savingDraft}
                      className="inline-flex min-h-10 items-center gap-1.5 whitespace-nowrap rounded-sm bg-ink px-4 text-xs font-semibold text-canvas hover:bg-inkline disabled:opacity-60"
                    >
                      <CheckCircle2 className="h-4 w-4" strokeWidth={1.75} aria-hidden="true" />
                      <span>{savingDraft ? st.composer.saving : st.composer.saveDraftCta}</span>
                    </button>
                  </div>
                </div>
              </form>
            </section>
          )}
        </div>
      ) : null}

      {/* TAB 3: FOUR-EYES QUEUE */}
      {activeTab === "queue" ? (
        <div id="so-panel-queue" role="tabpanel" aria-labelledby="so-tab-queue">
          <section className="overflow-hidden rounded-md border border-hairline bg-surface">
            <div className="border-b border-hairline bg-hover px-4 py-2.5 text-xs font-semibold text-ink">
              {st.tables.queueTitle}
            </div>
            {queueOrders.length === 0 ? (
              <p className="p-6 text-center text-xs text-pebble">{st.tables.emptyQueue}</p>
            ) : (
              <div className="md:overflow-x-auto">
                <table id="so-queue-table" className="w-full border-collapse text-left text-xs">
                  <thead className="hidden border-b border-hairline font-semibold text-xs text-pebble md:table-header-group">
                    <tr>
                      <th scope="col" className="py-2 md:pl-4 md:pr-2">{st.tables.colOrderDoc}</th>
                      <th scope="col" className="py-2 md:px-2">{st.tables.colCustomerRef}</th>
                      <th scope="col" className="py-2 md:px-2 text-right">{st.tables.colRevisionAmount}</th>
                      <th scope="col" className="py-2 md:pl-2 md:pr-4 text-right">{st.tables.colAction}</th>
                    </tr>
                  </thead>
                  <tbody className="divide-y divide-hairline">
                    {queueOrders.map((so) => (
                      <tr key={so.salesOrderId} className="block p-3 md:table-row md:p-0">
                        <td className="block py-1 md:table-cell md:py-2.5 md:pl-4 md:pr-2">
                          <span className="block font-medium text-pebble md:hidden">{st.tables.colOrderDoc}</span>
                          <div className="font-code font-semibold tabular-nums text-ink">
                            {so.soNumber ?? so.draftCode}
                          </div>
                          <div className="font-code text-xs tabular-nums text-pebble">{so.orderDate}</div>
                        </td>
                        <td className="block py-1 md:table-cell md:py-2.5 md:px-2">
                          <span className="block font-medium text-pebble md:hidden">{st.tables.colCustomerRef}</span>
                          <div className="font-medium text-ink">
                            <span className="font-code">{so.customerCode}</span> · {so.customerName}
                          </div>
                          <div className="text-xs text-pebble">{so.deliveryAddressSnapshot}</div>
                        </td>
                        <td className="block py-1 md:table-cell md:py-2.5 md:px-2 md:text-right">
                          <span className="block font-medium text-pebble md:hidden">{st.tables.colRevisionAmount}</span>
                          <div className="font-code font-semibold tabular-nums text-ink">
                            {formatIdr(so.pendingGrandTotalAmount ?? so.currentGrandTotalAmount)}
                          </div>
                          <div className="text-xs text-pebble">
                            {st.tables.revPrefix} <span className="font-code tabular-nums">{so.latestRevisionNumber}</span>
                          </div>
                        </td>
                        <td className="block py-1 md:table-cell md:py-2.5 md:pl-2 md:pr-4 md:text-right">
                          <span className="block font-medium text-pebble md:hidden">{st.tables.colAction}</span>
                          <button
                            type="button"
                            data-testid={`queue-open-${so.soNumber ?? so.draftCode}`}
                            onClick={() => openOrderDetail(so.salesOrderId)}
                            className="inline-flex min-h-9 items-center gap-1 whitespace-nowrap rounded-sm bg-ink px-3 text-xs font-semibold text-canvas hover:bg-inkline"
                          >
                            <ShieldCheck className="h-3.5 w-3.5" strokeWidth={1.75} aria-hidden="true" />
                            <span>{st.tables.detailCta}</span>
                          </button>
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
    </div>
  );
}
