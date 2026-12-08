"use client";

import React, { useCallback, useEffect, useId, useLayoutEffect, useRef, useState } from "react";
import { Check, Copy } from "lucide-react";
import {
  ApiProblemError,
  changeOperatorRole,
  createOperator,
  decideSuperAdminRequest,
  fetchCurrentUser,
  fetchOperatorOperators,
  issueOperatorSetupLink,
  requestSuperAdmin,
  setOperatorState,
  type OperatorRosterItem,
  type OperatorRosterResponse,
} from "@/lib/api/client";
import { OPERATOR_MESSAGES } from "@/lib/i18n/operatorMessages";
import { useLocale } from "@/lib/i18n/LocaleProvider";
import { Badge, OperatorErrorState, formatDateTime } from "@/components/operator/operatorUi";

type Action =
  | { kind: "add" }
  | { kind: "role"; target: OperatorRosterItem }
  | { kind: "disable" | "enable" | "setup"; target: OperatorRosterItem }
  | { kind: "promote"; target: OperatorRosterItem }
  | { kind: "decide"; requestId: string; decision: "approve" | "reject" | "cancel"; targetName: string };

function maskLink(link: string): string {
  const marker = "#token=";
  const index = link.indexOf(marker);
  if (index < 0) return "••••••••••";
  return `${link.slice(0, index + marker.length)}••••••••••`;
}

const inputClass = "min-h-11 w-full rounded-sm border border-control bg-surface px-3 text-sm text-ink focus:border-ink focus:outline-none";
const labelClass = "block text-sm font-medium text-ink";

export default function OperatorTeamPage() {
  const { locale } = useLocale();
  const copy = OPERATOR_MESSAGES[locale];
  const t = copy.team;
  const [data, setData] = useState<OperatorRosterResponse | null>(null);
  const [me, setMe] = useState<{ userId: string; operatorRole: string | null } | null>(null);
  const [errorCode, setErrorCode] = useState<string | null>(null);
  const [loading, setLoading] = useState(true);
  const [action, setAction] = useState<Action | null>(null);
  const [receipt, setReceipt] = useState<string | null>(null);
  const [copied, setCopied] = useState(false);
  const [reason, setReason] = useState("");
  const [email, setEmail] = useState("");
  const [displayName, setDisplayName] = useState("");
  const [role, setRole] = useState("SALES");
  const [working, setWorking] = useState(false);
  const dialogRef = useRef<HTMLDialogElement>(null);
  const id = useId();

  const load = useCallback(async () => {
    setLoading(true);
    setErrorCode(null);
    try {
      const [roster, current] = await Promise.all([fetchOperatorOperators(), fetchCurrentUser()]);
      setData(roster);
      setMe(current ? { userId: current.userId, operatorRole: current.operatorRole ?? null } : null);
    } catch (err) {
      setErrorCode((err as ApiProblemError).errorCode ?? "unknown");
    } finally {
      setLoading(false);
    }
  }, []);

  useEffect(() => {
    // eslint-disable-next-line react-hooks/set-state-in-effect -- initial roster fetch starts after mount
    void load();
  }, [load]);

  useLayoutEffect(() => {
    const dialog = dialogRef.current;
    if (!dialog) return;
    if ((action || receipt) && !dialog.open) dialog.showModal();
    else if (!action && !receipt && dialog.open) dialog.close();
  }, [action, receipt]);

  if (errorCode && !data) return <OperatorErrorState copy={copy} code={errorCode} onRetry={() => void load()} />;

  const isSuperAdmin = me?.operatorRole === "SUPER_ADMIN";
  const operators = data?.operators ?? [];
  const requests = data?.pendingRequests ?? [];

  function open(next: Action) {
    setAction(next);
    setReason("");
    setErrorCode(null);
    setCopied(false);
    if (next.kind === "add") {
      setEmail("");
      setDisplayName("");
      setRole("SALES");
    }
    if (next.kind === "role") {
      setRole(next.target.role === "SALES" ? "SUPPORT" : "SALES");
    }
  }

  function rowActions(op: OperatorRosterItem, isSelf: boolean) {
    if (!isSuperAdmin) return null;
    if (isSelf) return <span className="text-xs text-pebble">{t.selfNote}</span>;
    return (
      <div className="flex flex-wrap gap-2">
        {op.role !== "SUPER_ADMIN" ? (
          <button type="button" onClick={() => open({ kind: "role", target: op })} className="text-sm font-medium text-ink underline-offset-2 hover:underline">
            {t.changeRole}
          </button>
        ) : null}
        {op.status === "ACTIVE" ? (
          <button type="button" onClick={() => open({ kind: "disable", target: op })} className="text-sm font-medium text-danger underline-offset-2 hover:underline">
            {t.disable}
          </button>
        ) : (
          <button type="button" onClick={() => open({ kind: "enable", target: op })} className="text-sm font-medium text-ink underline-offset-2 hover:underline">
            {t.enable}
          </button>
        )}
        <button type="button" onClick={() => open({ kind: "setup", target: op })} className="text-sm font-medium text-ink underline-offset-2 hover:underline">
          {t.sendSetupLink}
        </button>
        {op.role !== "SUPER_ADMIN" ? (
          <button type="button" onClick={() => open({ kind: "promote", target: op })} className="text-sm font-medium text-ink underline-offset-2 hover:underline">
            {t.requestPromotion}
          </button>
        ) : null}
      </div>
    );
  }

  function close() {
    if (working) return;
    setAction(null);
    setReceipt(null);
    setReason("");
    setErrorCode(null);
    setCopied(false);
  }

  async function copyLink() {
    if (!receipt) return;
    try {
      await navigator.clipboard.writeText(receipt);
      setCopied(true);
      setTimeout(() => setCopied(false), 2000);
    } catch {
      // clipboard unavailable; user copies manually
    }
  }

  async function confirm() {
    if (!action) return;
    if (!reason.trim()) {
      setErrorCode("reason_required");
      return;
    }
    setWorking(true);
    setErrorCode(null);
    try {
      if (action.kind === "add") {
        const result = await createOperator(email.trim(), displayName.trim(), role, reason.trim());
        setReceipt(result.setupLink);
      } else if (action.kind === "role") {
        await changeOperatorRole(action.target.userId, role, Number(action.target.version), reason.trim());
      } else if (action.kind === "disable" || action.kind === "enable") {
        await setOperatorState(action.target.userId, action.kind, Number(action.target.version), reason.trim());
      } else if (action.kind === "setup") {
        const result = await issueOperatorSetupLink(action.target.userId, reason.trim());
        setReceipt(result.setupLink);
      } else if (action.kind === "promote") {
        await requestSuperAdmin(action.target.userId, reason.trim());
      } else if (action.kind === "decide") {
        await decideSuperAdminRequest(action.requestId, action.decision, reason.trim());
      }
      setAction(null);
      setReason("");
      await load();
    } catch (err) {
      setErrorCode((err as ApiProblemError).errorCode ?? "unknown");
    } finally {
      setWorking(false);
    }
  }

  function dialogContent() {
    if (!action) return null;
    if (action.kind === "add") {
      return (
        <>
          <h2 className="text-lg font-semibold text-ink">{t.addHeading}</h2>
          <p className="mt-2 text-sm leading-relaxed text-pebble">{t.addLead}</p>
          <div className="mt-4 space-y-3">
            <div>
              <label htmlFor={`${id}-email`} className={labelClass}>{t.email}</label>
              <input id={`${id}-email`} type="email" required value={email} onChange={(e) => setEmail(e.target.value)} className={`mt-1 ${inputClass}`} />
            </div>
            <div>
              <label htmlFor={`${id}-name`} className={labelClass}>{t.displayName}</label>
              <input id={`${id}-name`} required value={displayName} onChange={(e) => setDisplayName(e.target.value)} className={`mt-1 ${inputClass}`} />
            </div>
            <div>
              <label htmlFor={`${id}-role`} className={labelClass}>{t.role}</label>
              <select id={`${id}-role`} value={role} onChange={(e) => setRole(e.target.value)} className={`mt-1 ${inputClass}`}>
                <option value="SALES">{t.roleLabels.SALES}</option>
                <option value="SUPPORT">{t.roleLabels.SUPPORT}</option>
              </select>
              <p className="mt-1 text-xs text-pebble">{t.superAdminNote}</p>
            </div>
          </div>
        </>
      );
    }
    const texts: Record<string, { title: string; body: string }> = {
      disable: { title: t.confirmDisableTitle, body: t.confirmDisableBody },
      enable: { title: t.confirmEnableTitle, body: t.confirmEnableBody },
      setup: { title: t.confirmSetupLinkTitle, body: t.confirmSetupLinkBody },
      promote: { title: t.confirmPromotionTitle, body: t.confirmPromotionBody },
    };
    if (action.kind === "role") {
      return (
        <>
          <h2 className="text-lg font-semibold text-ink">{t.confirmRoleTitle}</h2>
          <p className="mt-2 text-sm leading-relaxed text-pebble">{t.confirmRoleBody}</p>
          <div className="mt-4">
            <label htmlFor={`${id}-newrole`} className={labelClass}>{t.role}</label>
            <select id={`${id}-newrole`} value={role} onChange={(e) => setRole(e.target.value)} className={`mt-1 ${inputClass}`}>
              <option value="SALES">{t.roleLabels.SALES}</option>
              <option value="SUPPORT">{t.roleLabels.SUPPORT}</option>
            </select>
          </div>
        </>
      );
    }
    if (action.kind === "decide") {
      return (
        <>
          <h2 className="text-lg font-semibold text-ink">
            {action.decision === "approve" ? t.approve : action.decision === "reject" ? t.reject : t.cancel} — {action.targetName}
          </h2>
          <p className="mt-2 text-sm leading-relaxed text-pebble">{t.confirmPromotionBody}</p>
        </>
      );
    }
    const text = texts[action.kind];
    return (
      <>
        <h2 className="text-lg font-semibold text-ink">{text.title}</h2>
        <p className="mt-2 text-sm leading-relaxed text-pebble">{text.body}</p>
      </>
    );
  }

  const submitLabel = action?.kind === "add" ? t.submitAdd : copy.common.yes;

  return (
    <div className="space-y-5">
      <div className="flex flex-wrap items-start justify-between gap-3 border-b border-hairline pb-4">
        <div>
          <h1 className="font-display text-2xl font-medium tracking-[-0.02em] text-ink">{t.heading}</h1>
          <p className="mt-1 max-w-3xl text-sm leading-relaxed text-pebble">{t.lead}</p>
        </div>
        {isSuperAdmin ? (
          <button
            type="button"
            onClick={() => open({ kind: "add" })}
            className="inline-flex min-h-11 items-center rounded-sm bg-ink px-4 text-sm font-semibold text-canvas hover:bg-inkline"
          >
            {t.addOperator}
          </button>
        ) : null}
      </div>

      <section className="overflow-hidden rounded-md border border-hairline bg-surface" aria-label={t.heading}>
        <div className="hidden overflow-x-auto md:block">
          <table className="w-full min-w-[760px] border-collapse text-left text-sm">
            <thead className="border-b border-hairline bg-hover text-xs uppercase tracking-[0.08em] text-pebble">
              <tr>
                <th scope="col" className="px-4 py-3 font-medium">{t.name}</th>
                <th scope="col" className="px-4 py-3 font-medium">{t.email}</th>
                <th scope="col" className="px-4 py-3 font-medium">{t.role}</th>
                <th scope="col" className="px-4 py-3 font-medium">{t.status}</th>
                <th scope="col" className="px-4 py-3 font-medium">{t.mfa}</th>
                <th scope="col" className="px-4 py-3 font-medium">{t.lastSignIn}</th>
                {isSuperAdmin ? <th scope="col" className="px-4 py-3 font-medium">{t.actions}</th> : null}
              </tr>
            </thead>
            <tbody className="divide-y divide-hairline">
              {operators.map((op) => {
                const isSelf = me?.userId === op.userId;
                return (
                  <tr key={op.userId} className="hover:bg-hover/60">
                    <td className="px-4 py-3 font-medium text-ink">{op.displayName}</td>
                    <td className="px-4 py-3 text-ink">{op.email}</td>
                    <td className="px-4 py-3 text-ink">{t.roleLabels[op.role] ?? op.role}</td>
                    <td className="px-4 py-3"><Badge value={op.status} label={op.status === "ACTIVE" ? copy.common.active : copy.common.disabled} /></td>
                    <td className="px-4 py-3 text-pebble">{op.mfaEnrolled ? copy.common.yes : copy.common.no}</td>
                    <td className="px-4 py-3 text-pebble">{formatDateTime(op.lastSignedInAtUtc ?? null, locale, copy.common.never)}</td>
                    {isSuperAdmin ? (
                      <td className="px-4 py-3">
                        {rowActions(op, isSelf)}
                      </td>
                    ) : null}
                  </tr>
                );
              })}
            </tbody>
          </table>
        </div>
        <ul className="divide-y divide-hairline md:hidden">
          {operators.map((op) => {
            const isSelf = me?.userId === op.userId;
            return (
              <li key={op.userId} className="px-4 py-4">
                <div className="flex items-start justify-between gap-3">
                  <div className="min-w-0">
                    <p className="font-medium text-ink">{op.displayName}</p>
                    <p className="mt-0.5 break-all text-sm text-pebble">{op.email}</p>
                  </div>
                  <Badge value={op.status} label={op.status === "ACTIVE" ? copy.common.active : copy.common.disabled} />
                </div>
                <dl className="mt-3 grid grid-cols-2 gap-x-4 gap-y-2 text-sm">
                  <div>
                    <dt className="text-xs text-pebble">{t.role}</dt>
                    <dd className="text-ink">{t.roleLabels[op.role] ?? op.role}</dd>
                  </div>
                  <div>
                    <dt className="text-xs text-pebble">{t.mfa}</dt>
                    <dd className="text-ink">{op.mfaEnrolled ? copy.common.yes : copy.common.no}</dd>
                  </div>
                  <div className="col-span-2">
                    <dt className="text-xs text-pebble">{t.lastSignIn}</dt>
                    <dd className="text-ink">{formatDateTime(op.lastSignedInAtUtc ?? null, locale, copy.common.never)}</dd>
                  </div>
                </dl>
                {isSuperAdmin ? <div className="mt-3">{rowActions(op, isSelf)}</div> : null}
              </li>
            );
          })}
        </ul>
        {!loading && operators.length === 0 ? <p className="px-4 py-10 text-center text-sm text-pebble">{copy.common.empty}</p> : null}
        {loading ? <p className="px-4 py-10 text-center text-sm text-pebble">{copy.common.loading}</p> : null}
      </section>

      <section className="rounded-md border border-hairline bg-surface p-4 sm:p-5" aria-label={t.pendingRequests}>
        <h2 className="text-base font-semibold text-ink">{t.pendingRequests}</h2>
        {requests.length === 0 ? (
          <p className="mt-2 text-sm text-pebble">{t.emptyRequests}</p>
        ) : (
          <ul className="mt-3 divide-y divide-hairline">
            {requests.map((request) => {
              const isSelfInvolved = me?.userId === request.requestedByUserId || me?.userId === request.targetUserId;
              return (
                <li key={request.requestId} className="flex flex-wrap items-center justify-between gap-3 py-3">
                  <div>
                    <p className="text-sm font-medium text-ink">{request.targetDisplayName}</p>
                    <p className="mt-0.5 text-xs text-pebble">
                      {t.requestedBy} {request.requestedByDisplayName} · {t.expiresAt} {formatDateTime(request.expiresAtUtc, locale, copy.common.notAvailable)}
                    </p>
                    <p className="mt-0.5 text-xs text-pebble">{request.reason}</p>
                  </div>
                  {isSuperAdmin && !isSelfInvolved ? (
                    <div className="flex gap-2">
                      <button type="button" onClick={() => open({ kind: "decide", requestId: request.requestId, decision: "approve", targetName: request.targetDisplayName })} className="min-h-11 rounded-sm bg-ink px-3 text-sm font-semibold text-canvas hover:bg-inkline">
                        {t.approve}
                      </button>
                      <button type="button" onClick={() => open({ kind: "decide", requestId: request.requestId, decision: "reject", targetName: request.targetDisplayName })} className="min-h-11 rounded-sm border border-control px-3 text-sm font-medium text-ink hover:bg-hover">
                        {t.reject}
                      </button>
                    </div>
                  ) : null}
                  {isSuperAdmin && me?.userId === request.requestedByUserId ? (
                    <button type="button" onClick={() => open({ kind: "decide", requestId: request.requestId, decision: "cancel", targetName: request.targetDisplayName })} className="min-h-11 rounded-sm border border-control px-3 text-sm font-medium text-ink hover:bg-hover">
                      {t.cancel}
                    </button>
                  ) : null}
                </li>
              );
            })}
          </ul>
        )}
      </section>

      <dialog ref={dialogRef} className="fixed inset-0 m-auto max-h-[calc(100dvh-2rem)] w-[calc(100%-2rem)] max-w-md overflow-y-auto rounded-md border border-hairline bg-surface p-5 text-ink shadow-drawer backdrop:bg-night/32 dark:backdrop:bg-night/70 sm:p-6" onClose={() => { if (!working) { setAction(null); setReceipt(null); } }}>
        {receipt ? (
          <div>
            <h2 className="text-lg font-semibold text-ink">{t.receiptTitle}</h2>
            <p className="mt-2 text-sm leading-relaxed text-pebble">{t.receiptBody}</p>
            <p className="mt-3 break-all rounded-sm border border-control bg-hover px-3 py-2 font-code text-xs text-ink" data-testid="setup-link-receipt">{maskLink(receipt)}</p>
            <div className="mt-4 flex justify-end gap-2">
              <button type="button" onClick={() => void copyLink()} className="inline-flex min-h-11 items-center gap-1.5 rounded-sm border border-control px-3 text-sm font-medium text-ink hover:bg-hover">
                {copied ? <Check className="h-4 w-4" aria-hidden="true" /> : <Copy className="h-4 w-4" aria-hidden="true" />}
                {copied ? t.copied : t.copyLink}
              </button>
              <button type="button" onClick={close} className="min-h-11 rounded-sm bg-ink px-4 text-sm font-semibold text-canvas hover:bg-inkline">
                {t.done}
              </button>
            </div>
          </div>
        ) : (
          <form onSubmit={(event) => { event.preventDefault(); void confirm(); }}>
            {dialogContent()}
            <div className="mt-4">
              <label htmlFor={`${id}-reason`} className={labelClass}>{t.reasonLabel}</label>
              <textarea id={`${id}-reason`} required rows={2} maxLength={500} value={reason} onChange={(e) => setReason(e.target.value)} className="mt-1 w-full rounded-sm border border-control bg-surface px-3 py-2 text-sm text-ink focus:border-ink focus:outline-none" />
            </div>
            {errorCode ? <p role="alert" className="mt-2 text-sm text-danger">{copy.errors[errorCode] ?? copy.errors.unknown}</p> : null}
            <div className="mt-4 flex justify-end gap-2">
              <button type="button" onClick={close} disabled={working} className="min-h-11 rounded-sm border border-control px-4 text-sm font-medium text-ink hover:bg-hover">
                {copy.common.clear}
              </button>
              <button type="submit" disabled={working || (action?.kind === "add" && (!email.trim() || !displayName.trim()))} className="min-h-11 rounded-sm bg-ink px-4 text-sm font-semibold text-canvas hover:bg-inkline disabled:opacity-50">
                {submitLabel}
              </button>
            </div>
          </form>
        )}
      </dialog>
    </div>
  );
}
