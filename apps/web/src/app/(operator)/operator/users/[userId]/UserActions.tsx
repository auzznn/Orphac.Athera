"use client";

import React, { useId, useLayoutEffect, useRef, useState } from "react";
import { Check, Copy } from "lucide-react";
import {
  ApiProblemError,
  issueOperatorUserSetupLink,
  operatorUserAction,
  revokeOperatorUserSessions,
} from "@/lib/api/client";
import type { OperatorDict } from "@/lib/i18n/operatorMessages";
import { useOperatorRole } from "@/components/operator/useOperatorRole";

type Action = "deactivate" | "reactivate" | "revoke" | "reset";

function maskLink(link: string): string {
  const marker = "#token=";
  const index = link.indexOf(marker);
  if (index < 0) return "••••••••••";
  return `${link.slice(0, index + marker.length)}••••••••••`;
}

export function UserActions({
  copy,
  userId,
  isActive,
  isOperator,
  onDone,
}: {
  copy: OperatorDict;
  userId: string;
  isActive: boolean;
  isOperator: boolean;
  onDone: () => void;
}) {
  const ua = copy.userActions;
  const [action, setAction] = useState<Action | null>(null);
  const [reason, setReason] = useState("");
  const [working, setWorking] = useState(false);
  const [errorCode, setErrorCode] = useState<string | null>(null);
  const [notice, setNotice] = useState<string | null>(null);
  const [receipt, setReceipt] = useState<string | null>(null);
  const [copied, setCopied] = useState(false);
  const ref = useRef<HTMLDialogElement>(null);
  const id = useId();
  const operatorRole = useOperatorRole();

  useLayoutEffect(() => {
    const dialog = ref.current;
    if (!dialog) return;
    if ((action || receipt) && !dialog.open) dialog.showModal();
    else if (!action && !receipt && dialog.open) dialog.close();
  }, [action, receipt]);

  if (isOperator) {
    return (
      <section className="rounded-md border border-hairline bg-surface p-4 sm:p-5" aria-label={ua.heading}>
        <h2 className="text-base font-semibold text-ink">{ua.heading}</h2>
        <p className="mt-2 text-sm leading-relaxed text-pebble">{ua.operatorAccountNote}</p>
      </section>
    );
  }

  const titles: Record<Action, string> = {
    deactivate: ua.deactivateTitle,
    reactivate: ua.reactivateTitle,
    revoke: ua.revokeTitle,
    reset: ua.resetTitle,
  };
  const bodies: Record<Action, string> = {
    deactivate: ua.deactivateBody,
    reactivate: ua.reactivateBody,
    revoke: ua.revokeBody,
    reset: ua.resetBody,
  };
  const confirms: Record<Action, string> = {
    deactivate: ua.confirmDeactivate,
    reactivate: ua.confirmReactivate,
    revoke: ua.confirmRevoke,
    reset: ua.confirmReset,
  };

  function open(next: Action) {
    setAction(next);
    setErrorCode(null);
    setNotice(null);
    setReason("");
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
      // clipboard unavailable; user copies manually from the masked field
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
      if (action === "deactivate" || action === "reactivate") {
        const result = await operatorUserAction(userId, action, reason.trim());
        setNotice(
          action === "deactivate"
            ? result.changed ? ua.deactivated : ua.alreadyInactive
            : result.changed ? ua.reactivated : ua.alreadyActive);
      } else if (action === "revoke") {
        const result = await revokeOperatorUserSessions(userId, reason.trim());
        setNotice(`${ua.sessionsRevoked}: ${result.revokedCount}`);
      } else {
        const result = await issueOperatorUserSetupLink(userId, reason.trim());
        setReceipt(result.setupLink);
        setAction(null);
        setReason("");
        onDone();
        return;
      }
      setAction(null);
      setReason("");
      onDone();
    } catch (err) {
      setErrorCode((err as ApiProblemError).errorCode ?? "unknown");
    } finally {
      setWorking(false);
    }
  }

  const danger = action === "deactivate" || action === "revoke";
  const mayAct = operatorRole === "SUPPORT" || operatorRole === "SUPER_ADMIN";

  return (
    <section className="rounded-md border border-hairline bg-surface p-4 sm:p-5" aria-label={ua.heading}>
      <h2 className="text-base font-semibold text-ink">{ua.heading}</h2>
      <p className="mt-1 text-sm leading-relaxed text-pebble">{ua.lead}</p>
      {notice ? <p role="status" className="mt-2 text-sm font-medium text-ink">{notice}</p> : null}
      {mayAct ? (
      <div className="mt-3 flex flex-wrap gap-2">
        {isActive ? (
          <button
            type="button"
            onClick={() => open("deactivate")}
            className="inline-flex min-h-11 items-center rounded-sm border border-danger/40 px-3 text-sm font-semibold text-danger hover:bg-danger-wash"
          >
            {ua.deactivate}
          </button>
        ) : (
          <button
            type="button"
            onClick={() => open("reactivate")}
            className="inline-flex min-h-11 items-center rounded-sm border border-control px-3 text-sm font-semibold text-ink hover:bg-hover"
          >
            {ua.reactivate}
          </button>
        )}
        <button
          type="button"
          onClick={() => open("revoke")}
          className="inline-flex min-h-11 items-center rounded-sm border border-control px-3 text-sm font-semibold text-ink hover:bg-hover"
        >
          {ua.revokeSessions}
        </button>
        <button
          type="button"
          onClick={() => open("reset")}
          className="inline-flex min-h-11 items-center rounded-sm border border-control px-3 text-sm font-semibold text-ink hover:bg-hover"
        >
          {ua.resetLink}
        </button>
      </div>
      ) : null}

      <dialog
        ref={ref}
        aria-labelledby={`${id}-title`}
        aria-describedby={`${id}-body`}
        onCancel={(e) => { e.preventDefault(); close(); }}
        className="fixed inset-0 m-auto max-h-[calc(100dvh-2rem)] w-[calc(100%-2rem)] max-w-md overflow-y-auto rounded-md bg-surface p-5 text-ink shadow-drawer backdrop:bg-night/32 dark:backdrop:bg-night/70 sm:p-6"
      >
        {receipt ? (
          <div data-testid="reset-link-receipt">
            <h2 id={`${id}-title`} className="text-base font-semibold">{ua.receiptTitle}</h2>
            <p id={`${id}-body`} className="mt-2 text-sm leading-relaxed text-pebble">{ua.receiptBody}</p>
            <div className="mt-4 flex flex-wrap items-center gap-2 rounded-sm border border-hairline bg-hover px-3 py-2">
              <span className="min-w-0 flex-1 truncate font-code text-[13px] text-ink">{maskLink(receipt)}</span>
              <button
                type="button"
                onClick={() => void copyLink()}
                className="inline-flex min-h-9 items-center gap-1.5 rounded-sm bg-ink px-3 text-sm font-semibold text-canvas hover:bg-inkline"
              >
                {copied ? <Check className="h-4 w-4" strokeWidth={1.75} aria-hidden="true" /> : <Copy className="h-4 w-4" strokeWidth={1.75} aria-hidden="true" />}
                {copied ? ua.copied : ua.copyLink}
              </button>
            </div>
            <div className="mt-5 flex justify-end">
              <button type="button" onClick={close} className="inline-flex min-h-11 items-center rounded-sm bg-ink px-4 text-sm font-semibold text-canvas hover:bg-inkline">
                {ua.done}
              </button>
            </div>
          </div>
        ) : action ? (
          <div>
            <h2 id={`${id}-title`} className="text-base font-semibold">{titles[action]}</h2>
            <p id={`${id}-body`} className="mt-2 text-sm leading-relaxed text-pebble">{bodies[action]}</p>
            {action === "reset" ? (
              <p className="mt-2 text-sm leading-relaxed text-pebble">{ua.mfaNote}</p>
            ) : null}
            <div className="mt-4">
              <label htmlFor={`${id}-reason`} className="block text-sm font-medium text-ink">{ua.reasonLabel}</label>
              <textarea
                id={`${id}-reason`}
                rows={3}
                maxLength={500}
                value={reason}
                onChange={(e) => setReason(e.target.value)}
                className="mt-1 w-full rounded-sm border border-control bg-surface px-3 py-2 text-sm text-ink focus:border-ink focus:outline-none"
              />
            </div>
            {errorCode ? (
              <p role="alert" className="mt-2 text-sm text-danger">{copy.errors[errorCode] ?? copy.errors.unknown}</p>
            ) : null}
            <div className="mt-5 flex flex-wrap justify-end gap-2">
              <button
                type="button"
                disabled={working}
                onClick={close}
                className="inline-flex min-h-11 items-center rounded-sm border border-hairline bg-surface px-4 text-sm font-semibold text-ink hover:bg-hover disabled:opacity-50"
              >
                {ua.cancel}
              </button>
              <button
                type="button"
                disabled={working}
                onClick={() => void confirm()}
                className={`inline-flex min-h-11 items-center rounded-sm px-4 text-sm font-semibold disabled:opacity-50 ${danger ? "bg-danger text-canvas hover:opacity-90" : "bg-ink text-canvas hover:bg-inkline"}`}
              >
                {working ? ua.working : confirms[action]}
              </button>
            </div>
          </div>
        ) : null}
      </dialog>
    </section>
  );
}
