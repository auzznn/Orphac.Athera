"use client";

import React, { useId, useLayoutEffect, useRef, useState } from "react";
import { ApiProblemError, transitionOperatorPartner } from "@/lib/api/client";
import type { OperatorDict } from "@/lib/i18n/operatorMessages";

export function LifecycleControls({
  copy,
  tenantId,
  status,
  onDone,
}: {
  copy: OperatorDict;
  tenantId: string;
  status: string;
  onDone: () => void;
}) {
  const lc = copy.lifecycle;
  const [action, setAction] = useState<"suspend" | "resume" | null>(null);
  const [reason, setReason] = useState("");
  const [working, setWorking] = useState(false);
  const [errorCode, setErrorCode] = useState<string | null>(null);
  const [notice, setNotice] = useState<string | null>(null);
  const ref = useRef<HTMLDialogElement>(null);
  const id = useId();

  useLayoutEffect(() => {
    const dialog = ref.current;
    if (!dialog) return;
    if (action && !dialog.open) dialog.showModal();
    else if (!action && dialog.open) dialog.close();
  }, [action]);

  if (status === "ARCHIVED") return null;

  const target = status === "ACTIVE" ? "suspend" : status === "SUSPENDED" ? "resume" : null;

  async function confirm() {
    if (!action) return;
    if (!reason.trim()) {
      setErrorCode("reason_required");
      return;
    }
    setWorking(true);
    setErrorCode(null);
    try {
      const result = await transitionOperatorPartner(tenantId, action, reason.trim());
      setNotice(result.changed ? lc.changed : lc.unchanged);
      setAction(null);
      setReason("");
      onDone();
    } catch (err) {
      setErrorCode((err as ApiProblemError).errorCode ?? "unknown");
    } finally {
      setWorking(false);
    }
  }

  return (
    <>
      {notice ? <p role="status" className="self-center text-sm text-pebble">{notice}</p> : null}
      {target ? (
        <button
          type="button"
          onClick={() => { setAction(target); setErrorCode(null); setNotice(null); }}
          className={`inline-flex min-h-9 items-center rounded-sm border px-3 text-sm font-semibold ${target === "suspend" ? "border-danger/40 text-danger hover:bg-danger-wash" : "border-control text-ink hover:bg-hover"}`}
        >
          {target === "suspend" ? lc.suspend : lc.resume}
        </button>
      ) : null}

      <dialog
        ref={ref}
        aria-labelledby={`${id}-title`}
        aria-describedby={`${id}-body`}
        onCancel={(e) => { e.preventDefault(); if (!working) setAction(null); }}
        className="fixed inset-0 m-auto max-h-[calc(100dvh-2rem)] w-[calc(100%-2rem)] max-w-md overflow-y-auto rounded-md bg-surface p-5 text-ink shadow-drawer backdrop:bg-night/32 dark:backdrop:bg-night/70 sm:p-6"
      >
        <h2 id={`${id}-title`} className="text-base font-semibold">
          {action === "suspend" ? lc.suspendTitle : lc.resumeTitle}
        </h2>
        <p id={`${id}-body`} className="mt-2 text-sm leading-relaxed text-pebble">
          {action === "suspend" ? lc.suspendBody : lc.resumeBody}
        </p>
        <div className="mt-4">
          <label htmlFor={`${id}-reason`} className="block text-sm font-medium text-ink">{lc.reasonLabel}</label>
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
            onClick={() => setAction(null)}
            className="inline-flex min-h-11 items-center rounded-sm border border-hairline bg-surface px-4 text-sm font-semibold text-ink hover:bg-hover disabled:opacity-50"
          >
            {copy.profileSection.cancel}
          </button>
          <button
            type="button"
            disabled={working}
            onClick={() => void confirm()}
            className={`inline-flex min-h-11 items-center rounded-sm px-4 text-sm font-semibold disabled:opacity-50 ${action === "suspend" ? "bg-danger text-canvas hover:opacity-90" : "bg-ink text-canvas hover:bg-inkline"}`}
          >
            {working ? lc.working : action === "suspend" ? lc.confirmSuspend : lc.confirmResume}
          </button>
        </div>
      </dialog>
    </>
  );
}
