"use client";

import { useEffect, useRef, useState } from "react";
import Link from "next/link";
import { useParams, useRouter } from "next/navigation";
import {
  AlertCircle,
  ArrowLeft,
  CheckCircle2,
  Clock,
  Lock,
  RefreshCw,
  Send,
  ShieldCheck,
} from "lucide-react";
import { useRefreshShell, useSessionUser } from "@/components/AppShell";
import {
  ApiProblemError,
  ApprovalCasesResponse,
  createApprovalCase,
  decideApprovalCase,
  EntityWorkspaceDetailResponse,
  fetchApprovalCases,
  fetchEntityWorkspaceDetail,
} from "@/lib/api/client";
import { permissionLabel } from "@/lib/i18n/accessLabels";
import { useLocale } from "@/lib/i18n/LocaleProvider";
import { formatJakartaDateTime } from "@/lib/i18n/messages";

function ApprovalsSheet({ tenantId, entityId }: { tenantId: string; entityId: string }) {
  const router = useRouter();
  const routerRef = useRef(router);
  const currentUser = useSessionUser();
  const refreshShell = useRefreshShell();
  const { locale, t } = useLocale();

  const [detail, setDetail] = useState<EntityWorkspaceDetailResponse | null>(null);
  const [data, setData] = useState<ApprovalCasesResponse | null>(null);
  const [problem, setProblem] = useState<ApiProblemError | null>(null);
  const [loading, setLoading] = useState(true);
  const [reloadNonce, setReloadNonce] = useState(0);

  const [policyCode, setPolicyCode] = useState("SENSITIVE_ACCESS_CHANGE");
  const [permissionCode, setPermissionCode] = useState("inventory.read");
  const [reason, setReason] = useState("");
  const [reasonFieldError, setReasonFieldError] = useState<string | null>(null);
  const [submitting, setSubmitting] = useState(false);
  const [actionError, setActionError] = useState<string | null>(null);

  const [decisionReasons, setDecisionReasons] = useState<Record<string, string>>({});
  const [decisionFieldErrors, setDecisionFieldErrors] = useState<Record<string, string>>({});
  const [decidingAction, setDecidingAction] = useState<{
    caseId: string;
    decision: "APPROVED" | "REJECTED";
  } | null>(null);

  useEffect(() => {
    routerRef.current = router;
  }, [router]);

  useEffect(() => {
    let active = true;

    Promise.all([
      fetchEntityWorkspaceDetail(tenantId, entityId),
      fetchApprovalCases(tenantId, entityId),
    ])
      .then(([entityDetail, casesPayload]) => {
        if (!active) return;
        setDetail(entityDetail);
        setData(casesPayload);
        setProblem(null);
      })
      .catch((err) => {
        if (!active) return;
        const apiErr = err as ApiProblemError;
        if (apiErr.status === 401) {
          routerRef.current.replace("/login");
          return;
        }
        setProblem(apiErr);
      })
      .finally(() => {
        if (active) setLoading(false);
      });

    return () => {
      active = false;
    };
  }, [tenantId, entityId, reloadNonce]);

  async function handleSubmitRequest(event: React.FormEvent) {
    event.preventDefault();
    setActionError(null);
    setReasonFieldError(null);

    if (!reason.trim()) {
      setReasonFieldError(t.approvals.reasonRequiredError);
      return;
    }

    setSubmitting(true);
    try {
      await createApprovalCase(
        tenantId,
        entityId,
        {
          policyCode,
          targetPermissionCode: permissionCode,
          reason: reason.trim(),
        },
        crypto.randomUUID(),
      );
      setReason("");
      setReloadNonce((n) => n + 1);
    } catch (err) {
      const apiErr = err as ApiProblemError;
      setActionError(t.approvals.errors[apiErr.errorCode] ?? apiErr.detail ?? t.login.errors.unknown);
    } finally {
      setSubmitting(false);
    }
  }

  async function handleDecision(caseId: string, decision: "APPROVED" | "REJECTED") {
    setActionError(null);
    const note = (decisionReasons[caseId] ?? "").trim();
    if (!note) {
      setDecisionFieldErrors((prev) => ({ ...prev, [caseId]: t.approvals.decisionReasonRequired }));
      return;
    }

    setDecisionFieldErrors((prev) => {
      const next = { ...prev };
      delete next[caseId];
      return next;
    });
    setDecidingAction({ caseId, decision });
    try {
      await decideApprovalCase(tenantId, entityId, caseId, {
        decision,
        reason: note,
      });
      await refreshShell();
      setReloadNonce((n) => n + 1);
    } catch (err) {
      const apiErr = err as ApiProblemError;
      setActionError(t.approvals.errors[apiErr.errorCode] ?? apiErr.detail ?? t.login.errors.unknown);
    } finally {
      setDecidingAction(null);
    }
  }

  if (loading && !detail) {
    return (
      <div className="mx-auto max-w-5xl rounded-md border border-hairline bg-surface p-6">
        <div className="h-5 w-56 animate-pulse rounded-xs bg-canvas" />
        <p className="mt-3 text-sm text-pebble">{t.entitySheet.loadingEntity}</p>
      </div>
    );
  }

  if (problem || !detail || !data) {
    const status = problem?.status ?? 0;
    const isForbidden = status === 403;
    const isNotFound = status === 404;

    return (
      <div className="mx-auto max-w-2xl">
        <section
          role="alert"
          className={`rounded-md border bg-surface p-6 ${
            isForbidden ? "border-hairline" : "border-hairline"
          }`}
        >
          <div className="flex items-start gap-3">
            <span
              className={`inline-flex h-9 w-9 shrink-0 items-center justify-center rounded-sm border ${
                isForbidden
                  ? "bg-warn-wash text-warn"
                  : "bg-danger-wash text-danger"
              }`}
            >
              {isForbidden ? (
                <Lock className="h-4 w-4" strokeWidth={1.75} aria-hidden="true" />
              ) : (
                <AlertCircle className="h-4 w-4" strokeWidth={1.75} aria-hidden="true" />
              )}
            </span>
            <div className="space-y-2">
              <h1 className="text-base font-semibold text-ink">
                {isForbidden
                  ? t.entitySheet.forbiddenTitle
                  : isNotFound
                    ? t.entitySheet.unavailableTitle
                    : t.shell.errorHeading}
              </h1>
              <p className="text-sm text-pebble">
                {isForbidden
                  ? t.entitySheet.forbiddenBody
                  : isNotFound
                    ? t.entitySheet.unavailableBody
                    : problem?.detail ?? t.login.errors.upstream_unavailable}
              </p>
            </div>
          </div>
          <div className="mt-5 flex flex-wrap gap-3 border-t border-hairline pt-4">
            {!isForbidden && !isNotFound ? (
              <button
                type="button"
                onClick={() => {
                  setLoading(true);
                  setReloadNonce((n) => n + 1);
                }}
                className="inline-flex min-h-10 items-center gap-2 rounded-sm bg-ink px-3.5 text-sm font-semibold text-canvas"
              >
                <RefreshCw className="h-4 w-4" strokeWidth={1.75} aria-hidden="true" />
                <span>{t.shell.errorRetry}</span>
              </button>
            ) : null}
            <Link
              href="/workspaces"
              className="inline-flex min-h-10 items-center gap-2 rounded-sm border border-hairline bg-surface px-3.5 text-sm font-semibold text-ink hover:bg-canvas"
            >
              <ArrowLeft className="h-4 w-4" strokeWidth={1.75} aria-hidden="true" />
              <span>{t.entitySheet.returnWorkspaces}</span>
            </Link>
          </div>
        </section>
      </div>
    );
  }

  const canRequest = detail.effectivePermissions.includes("approval.request");
  const canDecide = detail.effectivePermissions.includes("approval.decide");

  return (
    <div className="mx-auto max-w-5xl space-y-6">
      <div className="flex flex-wrap items-start justify-between gap-4 border-b border-hairline pb-4">
        <div>
          <h1 className="font-display text-2xl font-medium tracking-[-0.02em] text-ink">
            {t.approvals.heading}
          </h1>
          <p className="mt-1 text-sm text-pebble">
            <span className="font-code font-semibold tabular-nums text-ink">
              {detail.tenant.code} · {detail.entity.code}
            </span>
            {" — "}
            <span>{t.approvals.lead}</span>
          </p>
        </div>

        <Link
          href={`/w/${tenantId}/${entityId}`}
          className="inline-flex min-h-9 shrink-0 items-center gap-1.5 rounded-sm border border-hairline bg-surface px-3 text-xs font-semibold text-ink hover:bg-canvas"
        >
          <ArrowLeft className="h-3.5 w-3.5" strokeWidth={1.75} aria-hidden="true" />
          <span>{detail.entity.code}</span>
        </Link>
      </div>

      {actionError ? (
        <div
          role="alert"
          className="flex items-start gap-2.5 rounded-sm bg-danger-wash px-3.5 py-3 text-sm text-danger"
        >
          <AlertCircle className="mt-0.5 h-4 w-4 shrink-0" strokeWidth={1.75} aria-hidden="true" />
          <span>{actionError}</span>
        </div>
      ) : null}

      {canRequest ? (
        <section className="overflow-hidden rounded-md border border-hairline bg-surface">
          <div className="flex items-center gap-2 border-b border-hairline bg-canvas px-4 py-2.5">
            <Send className="h-4 w-4 text-pebble" strokeWidth={1.75} aria-hidden="true" />
            <h2 className="text-xs font-semibold text-ink">{t.approvals.requestCardTitle}</h2>
          </div>

          <form onSubmit={handleSubmitRequest} noValidate className="grid grid-cols-1 gap-4 p-4 sm:grid-cols-12">
            <div className="sm:col-span-4">
              <label htmlFor="approval-policy" className="block text-xs font-semibold text-pebble">
                {t.approvals.policyLabel}
              </label>
              <select
                id="approval-policy"
                value={policyCode}
                onChange={(e) => setPolicyCode(e.target.value)}
                className="mt-1.5 min-h-10 w-full rounded-sm border border-control bg-surface px-3 text-sm text-ink"
              >
                {data.policies.map((p) => (
                  <option key={p.policyId} value={p.policyCode}>
                    {t.approvals.policyLabels[p.policyCode] ?? p.name}
                  </option>
                ))}
              </select>
            </div>

            <div className="sm:col-span-3">
              <label htmlFor="approval-permission" className="block text-xs font-semibold text-pebble">
                {t.approvals.permissionLabel}
              </label>
              <select
                id="approval-permission"
                value={permissionCode}
                onChange={(e) => setPermissionCode(e.target.value)}
                className="mt-1.5 min-h-10 w-full rounded-sm border border-control bg-surface px-3 text-sm text-ink"
              >
                {data.requestablePermissions.map((perm) => (
                  <option key={perm} value={perm}>
                    {permissionLabel(perm, locale)}
                  </option>
                ))}
              </select>
            </div>

            <div className="sm:col-span-5">
              <label htmlFor="approval-reason" className="block text-xs font-semibold text-pebble">
                {t.approvals.reasonLabel}
              </label>
              <input
                id="approval-reason"
                type="text"
                aria-invalid={Boolean(reasonFieldError)}
                aria-describedby={reasonFieldError ? "approval-reason-error" : undefined}
                value={reason}
                onChange={(e) => {
                  setReason(e.target.value);
                  setReasonFieldError(null);
                }}
                placeholder={t.approvals.reasonPlaceholder}
                className={`mt-1.5 h-10 w-full rounded-sm border bg-surface px-3 text-sm text-ink ${
                  reasonFieldError ? "border-danger" : "border-control"
                }`}
              />
              {reasonFieldError ? (
                <p id="approval-reason-error" role="alert" className="mt-1 text-xs text-danger">
                  {reasonFieldError}
                </p>
              ) : null}
            </div>

            <div className="sm:col-span-12">
              <button
                type="submit"
                disabled={submitting}
                className="inline-flex min-h-10 items-center gap-2 rounded-sm bg-ink px-4 text-sm font-semibold text-canvas hover:bg-inkline disabled:opacity-60"
              >
                <span>{submitting ? t.approvals.submitBusy : t.approvals.submitButton}</span>
              </button>
            </div>
          </form>
        </section>
      ) : null}

      <section className="overflow-hidden rounded-md border border-hairline bg-surface">
        <div className="flex items-center gap-2 border-b border-hairline bg-canvas px-4 py-2.5">
          <ShieldCheck className="h-4 w-4 text-pebble" strokeWidth={1.75} aria-hidden="true" />
          <h2 className="text-xs font-semibold text-ink">{t.approvals.casesCardTitle}</h2>
        </div>

        {data.cases.length === 0 ? (
          <p className="p-6 text-sm text-pebble">{t.approvals.emptyCases}</p>
        ) : (
          <div className="overflow-x-auto">
            <table className="w-full border-collapse text-left text-[13px]">
              <thead className="hidden border-b border-hairline bg-canvas text-xs font-semibold text-pebble md:table-header-group">
                <tr>
                  <th scope="col" className="px-4 py-2.5">{t.approvals.colCase}</th>
                  <th scope="col" className="px-4 py-2.5">{t.approvals.colRequester}</th>
                  <th scope="col" className="px-4 py-2.5">{t.approvals.colStatus}</th>
                  <th scope="col" className="px-4 py-2.5">{t.approvals.colDecisionAction}</th>
                </tr>
              </thead>
              <tbody>
                {data.cases.map((item) => {
                  const isPending = item.status === "PENDING";
                  const isApproved = item.status === "APPROVED";
                  const isSelf =
                    item.requestedByUserId.toLowerCase() === currentUser.userId.toLowerCase() ||
                    item.targetUserId.toLowerCase() === currentUser.userId.toLowerCase();
                  const rowFieldErr = decisionFieldErrors[item.caseId];
                  const isDecidingRow = decidingAction?.caseId === item.caseId;
                  const needsMfaSetup = isPending && canDecide && !isSelf && item.requiresApproverMfa && !currentUser.mfaEnabled;

                  const statusClass = isApproved
                    ? "bg-ok-wash text-ok"
                    : isPending
                      ? "bg-warn-wash text-warn"
                      : "bg-danger-wash text-danger";

                  return (
                    <tr
                      key={item.caseId}
                      className="block border-b border-hairline p-4 last:border-b-0 md:table-row md:p-0"
                    >
                      <td className="block pb-2 md:table-cell md:px-4 md:py-3 md:align-top">
                        <div className="flex flex-wrap items-center gap-2">
                          <span className="text-xs font-semibold text-ink">
                            {permissionLabel(item.targetPermissionCode, locale)}
                          </span>
                          {item.requiresApproverMfa ? (
                            <span className="inline-flex items-center gap-1.5 rounded-full bg-warn-wash px-2.5 py-1 text-xs font-semibold text-warn">
                              <Clock className="h-3.5 w-3.5 shrink-0" strokeWidth={1.75} aria-hidden="true" />
                              <span>{t.approvals.mfaRequiredTag}</span>
                            </span>
                          ) : null}
                        </div>
                        <p className="mt-1 text-sm text-ink">{item.requestReason}</p>
                        <p className="mt-0.5 text-xs text-pebble">{t.approvals.policyLabels[item.policyCode] ?? data.policies.find((policy) => policy.policyId === item.policyId)?.name ?? item.policyCode}</p>
                      </td>

                      <td className="block pb-2 md:table-cell md:px-4 md:py-3 md:align-top">
                        <span className="mb-0.5 block text-xs font-medium text-pebble md:hidden">
                          {t.approvals.colRequester}
                        </span>
                        <p className="text-xs font-medium text-ink">{item.requestedByName}</p>
                        <p className="font-code text-xs tabular-nums text-pebble">
                          {formatJakartaDateTime(item.requestedAtUtc, locale)}
                        </p>
                        {item.decidedByName ? (
                          <div className="mt-1.5 border-t border-hairline pt-1.5 text-xs text-pebble">
                            <p>
                              {t.approvals.decidedPrefix}:{" "}
                              <span className="font-medium text-ink">{item.decidedByName}</span>
                            </p>
                            {item.decidedAtUtc ? (
                              <p className="font-code text-xs tabular-nums text-pebble">
                                {formatJakartaDateTime(item.decidedAtUtc, locale)}
                              </p>
                            ) : null}
                            <p className="text-ink">{item.decisionReason}</p>
                          </div>
                        ) : null}
                      </td>

                      <td className="block pb-2 md:table-cell md:px-4 md:py-3 md:align-top">
                        <span className="mb-1 block text-xs font-medium text-pebble md:hidden">
                          {t.approvals.colStatus}
                        </span>
                        <span className={`inline-flex items-center gap-1.5 rounded-full px-2.5 py-1 text-xs font-semibold ${statusClass}`}>
                          {isApproved ? (
                            <CheckCircle2 className="h-3.5 w-3.5 shrink-0" strokeWidth={1.75} aria-hidden="true" />
                          ) : isPending ? (
                            <Clock className="h-3.5 w-3.5 shrink-0" strokeWidth={1.75} aria-hidden="true" />
                          ) : (
                            <AlertCircle className="h-3.5 w-3.5 shrink-0" strokeWidth={1.75} aria-hidden="true" />
                          )}
                          <span>
                            {isApproved
                              ? t.approvals.statusApproved
                              : isPending
                                ? t.approvals.statusPending
                                : t.approvals.statusRejected}
                          </span>
                        </span>
                      </td>

                      <td
                        className={`${
                          isPending && (isSelf || canDecide) ? "block pt-1" : "hidden md:table-cell"
                        } md:px-4 md:py-3 md:align-top`}
                      >
                        {isPending && isSelf ? (
                          <div className="flex items-start gap-2 rounded-sm bg-warn-wash px-3.5 py-3 text-xs text-warn">
                            <Lock className="mt-0.5 h-3.5 w-3.5 shrink-0" strokeWidth={1.75} aria-hidden="true" />
                            <span>{t.approvals.selfApprovalNotice}</span>
                          </div>
                        ) : isPending && canDecide ? (
                          <div className="space-y-2">
                            {needsMfaSetup ? (
                              <div className="flex items-start gap-2 rounded-sm bg-warn-wash px-3.5 py-3 text-xs text-warn">
                                <Clock className="mt-0.5 h-3.5 w-3.5 shrink-0" strokeWidth={1.75} aria-hidden="true" />
                                <div>
                                  <p>{t.approvals.mfaEnrollPrompt}</p>
                                  <Link href="/" className="mt-1 inline-block font-semibold underline">
                                    {t.approvals.mfaEnrollLink}
                                  </Link>
                                </div>
                              </div>
                            ) : null}
                            <div>
                              <input
                                type="text"
                                aria-label={`${t.approvals.colDecisionAction} (${permissionLabel(item.targetPermissionCode, locale)} — ${item.requestedByName})`}
                                aria-invalid={Boolean(rowFieldErr)}
                                aria-describedby={rowFieldErr ? `decision-err-${item.caseId}` : undefined}
                                value={decisionReasons[item.caseId] ?? ""}
                                onChange={(e) => {
                                  const val = e.target.value;
                                  setDecisionReasons((prev) => ({ ...prev, [item.caseId]: val }));
                                  setDecisionFieldErrors((prev) => {
                                    const next = { ...prev };
                                    delete next[item.caseId];
                                    return next;
                                  });
                                }}
                                placeholder={t.approvals.decisionReasonPlaceholder}
                                className={`h-9 w-full rounded-sm border bg-surface px-2.5 text-xs text-ink ${
                                  rowFieldErr ? "border-danger" : "border-control"
                                }`}
                              />
                              {rowFieldErr ? (
                                <p
                                  id={`decision-err-${item.caseId}`}
                                  role="alert"
                                  className="mt-1 text-xs text-danger"
                                >
                                  {rowFieldErr}
                                </p>
                              ) : null}
                            </div>
                            <div className="flex flex-wrap gap-2">
                              <button
                                type="button"
                                disabled={isDecidingRow || needsMfaSetup}
                                aria-label={`${t.approvals.approveButton} (${permissionLabel(item.targetPermissionCode, locale)} — ${item.requestedByName})`}
                                onClick={() => handleDecision(item.caseId, "APPROVED")}
                                className="inline-flex min-h-9 items-center rounded-sm bg-ink px-3 text-xs font-semibold text-canvas hover:bg-inkline disabled:opacity-60"
                              >
                                {isDecidingRow && decidingAction.decision === "APPROVED"
                                  ? t.approvals.decidingBusy
                                  : t.approvals.approveButton}
                              </button>
                              <button
                                type="button"
                                disabled={isDecidingRow || needsMfaSetup}
                                aria-label={`${t.approvals.rejectButton} (${permissionLabel(item.targetPermissionCode, locale)} — ${item.requestedByName})`}
                                onClick={() => handleDecision(item.caseId, "REJECTED")}
                                className="inline-flex min-h-9 items-center rounded-sm border border-hairline bg-surface px-3 text-xs font-semibold text-danger hover:bg-danger-wash disabled:opacity-60"
                              >
                                {isDecidingRow && decidingAction.decision === "REJECTED"
                                  ? t.approvals.decidingBusy
                                  : t.approvals.rejectButton}
                              </button>
                            </div>
                          </div>
                        ) : (
                          <span className="text-xs text-pebble">—</span>
                        )}
                      </td>
                    </tr>
                  );
                })}
              </tbody>
            </table>
          </div>
        )}
      </section>
    </div>
  );
}

export default function ApprovalsPage() {
  const params = useParams<{ tenantId: string; entityId: string }>();
  const tenantId = typeof params?.tenantId === "string" ? params.tenantId : "";
  const entityId = typeof params?.entityId === "string" ? params.entityId : "";

  return <ApprovalsSheet key={`${tenantId}:${entityId}`} tenantId={tenantId} entityId={entityId} />;
}
