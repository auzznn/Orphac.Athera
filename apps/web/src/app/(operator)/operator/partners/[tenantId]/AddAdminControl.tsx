"use client";

import React, { useId, useLayoutEffect, useRef, useState } from "react";
import { Check, Copy } from "lucide-react";
import { ApiProblemError, addOperatorEntityAdmin, type AddOperatorEntityAdminResponse } from "@/lib/api/client";
import type { OperatorDict } from "@/lib/i18n/operatorMessages";

export function AddAdminControl({
  copy,
  tenantId,
  entityId,
  onDone,
}: {
  copy: OperatorDict;
  tenantId: string;
  entityId: string;
  onDone: () => void;
}) {
  const aa = copy.addAdmin;
  const [open, setOpen] = useState(false);
  const [email, setEmail] = useState("");
  const [displayName, setDisplayName] = useState("");
  const [reason, setReason] = useState("");
  const [working, setWorking] = useState(false);
  const [errorCode, setErrorCode] = useState<string | null>(null);
  const [receipt, setReceipt] = useState<AddOperatorEntityAdminResponse | null>(null);
  const [copied, setCopied] = useState(false);
  const ref = useRef<HTMLDialogElement>(null);
  const id = useId();

  useLayoutEffect(() => {
    const dialog = ref.current;
    if (!dialog) return;
    if ((open || receipt) && !dialog.open) dialog.showModal();
    else if (!open && !receipt && dialog.open) dialog.close();
  }, [open, receipt]);

  async function submit(event: React.FormEvent<HTMLFormElement>) {
    event.preventDefault();
    if (!reason.trim()) {
      setErrorCode("reason_required");
      return;
    }
    setWorking(true);
    setErrorCode(null);
    try {
      const result = await addOperatorEntityAdmin(tenantId, entityId, email.trim(), displayName.trim(), reason.trim());
      setReceipt(result);
      setOpen(false);
      onDone();
    } catch (err) {
      setErrorCode((err as ApiProblemError).errorCode ?? "unknown");
    } finally {
      setWorking(false);
    }
  }

  async function copyLink() {
    if (!receipt) return;
    try {
      await navigator.clipboard.writeText(receipt.setupLink);
      setCopied(true);
      setTimeout(() => setCopied(false), 2000);
    } catch {
      // clipboard unavailable; user copies manually
    }
  }

  function close() {
    setOpen(false);
    setReceipt(null);
    setEmail("");
    setDisplayName("");
    setReason("");
    setErrorCode(null);
  }

  return (
    <>
      <button
        type="button"
        onClick={() => { setOpen(true); setErrorCode(null); }}
        className="inline-flex min-h-9 items-center rounded-sm border border-control px-3 text-sm font-semibold text-ink hover:bg-hover"
      >
        {aa.action}
      </button>

      <dialog
        ref={ref}
        aria-labelledby={`${id}-title`}
        onCancel={(e) => { e.preventDefault(); if (!working) close(); }}
        className="fixed inset-0 m-auto max-h-[calc(100dvh-2rem)] w-[calc(100%-2rem)] max-w-md overflow-y-auto rounded-md bg-surface p-5 text-ink shadow-drawer backdrop:bg-night/32 dark:backdrop:bg-night/70 sm:p-6"
      >
        {receipt ? (
          <div data-testid="add-admin-receipt">
            <h2 id={`${id}-title`} className="text-base font-semibold">{aa.receiptTitle}</h2>
            <p className="mt-2 text-sm leading-relaxed text-pebble">{aa.receiptBody}</p>
            <div className="mt-4 flex flex-wrap items-center gap-2 rounded-sm border border-hairline bg-hover px-3 py-2">
              <span className="min-w-0 flex-1 truncate font-code text-[13px] text-ink">{receipt.setupLink}</span>
              <button
                type="button"
                onClick={() => void copyLink()}
                className="inline-flex min-h-9 items-center gap-1.5 rounded-sm bg-ink px-3 text-sm font-semibold text-canvas hover:bg-inkline"
              >
                {copied ? <Check className="h-4 w-4" strokeWidth={1.75} aria-hidden="true" /> : <Copy className="h-4 w-4" strokeWidth={1.75} aria-hidden="true" />}
                {copied ? aa.copied : aa.copyLink}
              </button>
            </div>
            <div className="mt-5 flex justify-end">
              <button type="button" onClick={close} className="inline-flex min-h-11 items-center rounded-sm bg-ink px-4 text-sm font-semibold text-canvas hover:bg-inkline">
                {aa.done}
              </button>
            </div>
          </div>
        ) : (
          <form onSubmit={submit}>
            <h2 id={`${id}-title`} className="text-base font-semibold">{aa.title}</h2>
            <p className="mt-2 text-sm leading-relaxed text-pebble">{aa.body}</p>
            <div className="mt-4 space-y-4">
              <div>
                <label htmlFor={`${id}-email`} className="block text-sm font-medium text-ink">{aa.email}</label>
                <input id={`${id}-email`} type="email" required value={email} onChange={(e) => setEmail(e.target.value)} className="mt-1 min-h-11 w-full rounded-sm border border-control bg-surface px-3 text-sm text-ink focus:border-ink focus:outline-none" />
              </div>
              <div>
                <label htmlFor={`${id}-name`} className="block text-sm font-medium text-ink">{aa.displayName}</label>
                <input id={`${id}-name`} required value={displayName} onChange={(e) => setDisplayName(e.target.value)} className="mt-1 min-h-11 w-full rounded-sm border border-control bg-surface px-3 text-sm text-ink focus:border-ink focus:outline-none" />
              </div>
              <div>
                <label htmlFor={`${id}-reason`} className="block text-sm font-medium text-ink">{aa.reasonLabel}</label>
                <textarea id={`${id}-reason`} required rows={2} maxLength={500} value={reason} onChange={(e) => setReason(e.target.value)} className="mt-1 w-full rounded-sm border border-control bg-surface px-3 py-2 text-sm text-ink focus:border-ink focus:outline-none" />
              </div>
            </div>
            {errorCode ? (
              <p role="alert" className="mt-2 text-sm text-danger">{copy.errors[errorCode] ?? copy.errors.unknown}</p>
            ) : null}
            <div className="mt-5 flex flex-wrap justify-end gap-2">
              <button type="button" disabled={working} onClick={close} className="inline-flex min-h-11 items-center rounded-sm border border-hairline bg-surface px-4 text-sm font-semibold text-ink hover:bg-hover disabled:opacity-50">
                {copy.profileSection.cancel}
              </button>
              <button type="submit" disabled={working} className="inline-flex min-h-11 items-center rounded-sm bg-ink px-4 text-sm font-semibold text-canvas hover:bg-inkline disabled:opacity-50">
                {working ? aa.working : aa.submit}
              </button>
            </div>
          </form>
        )}
      </dialog>
    </>
  );
}
