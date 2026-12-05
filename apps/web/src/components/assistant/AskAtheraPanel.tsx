"use client";

import React, { useCallback, useEffect, useRef, useState, useSyncExternalStore } from "react";
import Link from "next/link";
import { AlertCircle, ArrowUp, Paperclip, Plus, X } from "lucide-react";
import { useLocale } from "@/lib/i18n/LocaleProvider";
import { useAssistantMessages } from "@/lib/i18n/assistantMessages";
import { useRouter } from "next/navigation";
import { useAskAthera, type AssistantErrorKind } from "./AskAtheraProvider";
import { DraftCard } from "./AssistantDraftCard";

const RETRYABLE = new Set<AssistantErrorKind>(["busy", "unavailable"]);

function replaceToken(template: string, key: string, value: string | number) {
  return template.replaceAll(`{${key}}`, String(value));
}

export function evidenceHref(base: string, citation: { recordType: string; recordId: string }) {
  const id = encodeURIComponent(citation.recordId);
  switch (citation.recordType) {
    case "PURCHASE_ORDER":
      return `${base}/procurement?open=${id}`;
    case "SALES_ORDER":
      return `${base}/sales-orders?open=${id}`;
    case "GOODS_RECEIPT":
    case "VALUED_ACCEPTANCE":
      return `${base}/receiving`;
    case "ITEM":
      return `${base}/catalog`;
    case "PARTNER":
      return `${base}/partners`;
    case "SUPPLIER_BILL":
      return `${base}/payables`;
    case "SUPPLIER_PAYMENT":
      return `${base}/payments`;
    case "SUPPLIER_RETURN":
      return `${base}/returns`;
    case "CUSTOMER_INVOICE":
      return `${base}/billing`;
    case "JOURNAL":
      return `${base}/finance`;
    default:
      return base;
  }
}

function useDocked() {
  return useSyncExternalStore(
    (callback) => {
      const media = window.matchMedia("(min-width: 1440px)");
      media.addEventListener("change", callback);
      return () => media.removeEventListener("change", callback);
    },
    () => window.matchMedia("(min-width: 1440px)").matches,
    () => false,
  );
}

export function AskAtheraPanel() {
  const docked = useDocked();
  const ask = useAskAthera();
  const { locale } = useLocale();
  const m = useAssistantMessages(locale);
  const [draft, setDraft] = useState("");
  const [file, setFile] = useState<File | null>(null);
  const [attachError, setAttachError] = useState<string | null>(null);
  const fileInputRef = useRef<HTMLInputElement | null>(null);
  const router = useRouter();
  const panelRef = useRef<HTMLElement | null>(null);
  const composerRef = useRef<HTMLTextAreaElement | null>(null);
  const messagesRef = useRef<HTMLDivElement | null>(null);

  const resize = useCallback(() => {
    const el = composerRef.current;
    if (!el) return;
    el.style.height = "0px";
    el.style.height = `${Math.min(Math.max(el.scrollHeight, 38), 104)}px`;
  }, []);

  useEffect(() => {
    if (!ask.open) return;
    const id = window.setTimeout(() => composerRef.current?.focus(), 0);
    return () => window.clearTimeout(id);
  }, [ask.open]);

  useEffect(() => resize(), [draft, resize]);

  useEffect(() => {
    if (typeof messagesRef.current?.scrollTo === "function") {
      messagesRef.current.scrollTo({ top: messagesRef.current.scrollHeight });
    }
  }, [ask.turns, ask.working]);

  useEffect(() => {
    if (!ask.open || docked) return;
    const previous = document.body.style.overflow;
    document.body.style.overflow = "hidden";
    return () => { document.body.style.overflow = previous; };
  }, [ask.open, docked]);

  const close = ask.close;

  useEffect(() => {
    if (!ask.open) return;
    const modal = !docked;
    const onKey = (event: KeyboardEvent) => {
      if (!modal) return;
      if (event.key === "Escape") {
        event.preventDefault();
        close();
        return;
      }
      if (event.key !== "Tab" || !panelRef.current) return;
      const focusables = Array.from(
        panelRef.current.querySelectorAll<HTMLElement>('a[href],button:not([disabled]),textarea:not([disabled])'),
      ).filter((el) => el.offsetParent !== null);
      if (focusables.length === 0) return;
      const first = focusables[0];
      const last = focusables[focusables.length - 1];
      if (event.shiftKey && document.activeElement === first) {
        event.preventDefault();
        last.focus();
      } else if (!event.shiftKey && document.activeElement === last) {
        event.preventDefault();
        first.focus();
      }
    };
    document.addEventListener("keydown", onKey);
    return () => document.removeEventListener("keydown", onKey);
  }, [ask.open, close, docked]);

  if (!ask.open || !ask.entityId || !ask.status?.enabled || !ask.status.canUse) return null;

  const base = `/w/${ask.tenantId}/${ask.entityId}`;
  const examples = [...m.examples];
  if (ask.record?.recordType === "PURCHASE_ORDER") examples.unshift(m.examplePurchaseOrder);
  if (ask.record?.recordType === "SALES_ORDER") examples.unshift(m.exampleSalesOrder);
  const remaining = 4000 - draft.length;

  async function submit(question = draft) {
    const text = question.trim();
    if ((!text && !file) || ask.working || text.length > 4000) return;
    const f = file;
    setDraft("");
    setFile(null);
    setAttachError(null);
    await ask.send(text, f ? { file: f } : undefined);
  }

  function pickFile(selected: File | null) {
    setAttachError(null);
    if (!selected) return;
    if (selected.type !== "application/pdf" && !selected.name.toLowerCase().endsWith(".pdf")) {
      setAttachError(m.attachmentNotPdf);
      return;
    }
    if (selected.size > 5 * 1024 * 1024) {
      setAttachError(m.attachmentTooLarge);
      return;
    }
    setFile(selected);
  }

  function reviewProposal(proposalId: string) {
    if (!docked) ask.setOpen(false);
    router.push(`${base}/sales-orders?assistantProposal=${proposalId}`);
  }

  const panel = (
    <aside
      ref={panelRef}
      id="ask-athera-panel"
      aria-label={m.title}
      role={!docked ? "dialog" : undefined}
      aria-modal={!docked ? true : undefined}
      className="fixed inset-0 z-50 flex flex-col border-l border-hairline bg-surface shadow-drawer min-[1024px]:inset-y-0 min-[1024px]:left-auto min-[1024px]:w-[400px] min-[1440px]:sticky min-[1440px]:top-0 min-[1440px]:z-auto min-[1440px]:h-dvh min-[1440px]:shrink-0 min-[1440px]:shadow-none"
    >
      <header className="flex h-12 shrink-0 items-center gap-2 border-b border-hairline px-3">
        {/* eslint-disable-next-line @next/next/no-img-element */}
        <img src="/brand/athera-mark-small.svg" alt="" width={20} height={20} className="dark:hidden" />
        {/* eslint-disable-next-line @next/next/no-img-element */}
        <img src="/brand/athera-mark-small-night.svg" alt="" width={20} height={20} className="hidden dark:block" />
        <h2 className="min-w-0 flex-1 truncate text-sm font-semibold text-ink">{m.title}</h2>
        <button type="button" aria-label={m.newConversation} title={m.newConversation} onClick={ask.newConversation} className="inline-flex h-8 w-8 items-center justify-center rounded-sm text-pebble hover:bg-canvas hover:text-ink">
          <Plus className="h-4 w-4" strokeWidth={1.75} aria-hidden="true" />
        </button>
        <button type="button" aria-label={m.close} onClick={close} className="inline-flex h-8 w-8 items-center justify-center rounded-sm text-pebble hover:bg-canvas hover:text-ink">
          <X className="h-4 w-4" strokeWidth={1.75} aria-hidden="true" />
        </button>
      </header>

      <div className="flex flex-wrap gap-1.5 border-b border-hairline px-3 py-2 text-xs font-medium text-ink">
        <div className="rounded-[8px] border border-cobalt-line bg-cobalt-wash px-2 py-1">{ask.entityName}</div>
        {ask.record ? (
          <div className="rounded-[8px] border border-cobalt-line bg-cobalt-wash px-2 py-1">
            {ask.record.recordType === "PURCHASE_ORDER"
              ? replaceToken(m.scopePurchaseOrder, "number", ask.record.number)
              : ask.record.recordType === "SALES_ORDER"
                ? replaceToken(m.scopeSalesOrder, "number", ask.record.number)
                : `${m.recordTypes[ask.record.recordType] ?? ask.record.recordType} ${ask.record.number}`}
          </div>
        ) : null}
      </div>

      <div ref={messagesRef} className="min-h-0 flex-1 overflow-y-auto px-3 py-4">
        {ask.turns.length === 0 ? (
          <div>
            <p className="text-sm leading-relaxed text-ink">{replaceToken(m.emptyLead, "entity", ask.entityName)}</p>
            <div className="mt-4 space-y-2">
              {examples.slice(0, 3).map((example) => (
                <button key={example} type="button" onClick={() => setDraft(example)} className="block w-full rounded-sm border border-hairline bg-surface px-3 py-2 text-left text-sm text-ink hover:bg-canvas">
                  {example}
                </button>
              ))}
            </div>
          </div>
        ) : (
          <div className="space-y-5">
            {ask.turns.map((turn) => (
              <div key={turn.runId}>
                <div className="flex justify-end">
                  <p className="max-w-[86%] whitespace-pre-wrap rounded-md bg-ink px-3 py-2 text-sm leading-relaxed text-canvas">{turn.question}</p>
                </div>
                {turn.error ? (
                  <div role="alert" className="mt-2 flex items-start gap-2.5 rounded-sm bg-danger-wash px-3 py-2 text-sm text-danger">
                    <AlertCircle className="mt-0.5 h-4 w-4 shrink-0" strokeWidth={1.75} aria-hidden="true" />
                    <div><p>{m.errors[turn.error]}</p>
                    {RETRYABLE.has(turn.error) ? (
                      <button type="button" onClick={() => void submit(turn.question)} className="mt-2 rounded-sm border border-hairline bg-surface px-2.5 py-1.5 text-xs font-semibold text-ink hover:bg-canvas">
                        {m.askAgain}
                      </button>
                    ) : null}</div>
                  </div>
                ) : turn.answer ? (
                  <div className="mt-3 flex items-start gap-2">
                    {/* eslint-disable-next-line @next/next/no-img-element */}
                    <img src="/brand/athera-mark-small.svg" alt="" width={18} height={18} className="mt-1 shrink-0 dark:hidden" />
                    {/* eslint-disable-next-line @next/next/no-img-element */}
                    <img src="/brand/athera-mark-small-night.svg" alt="" width={18} height={18} className="mt-1 hidden shrink-0 dark:block" />
                    <div className="min-w-0 flex-1">
                      <p className="whitespace-pre-wrap text-sm leading-relaxed text-ink">{turn.answer}</p>
                      {turn.citations.length > 0 ? (
                        <div className="mt-3">
                          <h3 className="text-xs font-semibold text-pebble">{m.evidenceHeading}</h3>
                          <div className="mt-1 divide-y divide-hairline border-y border-hairline">
                            {turn.citations.map((citation) => (
                              <Link key={`${citation.recordType}-${citation.recordId}`} href={evidenceHref(base, citation)} onClick={() => { if (!docked) ask.setOpen(false); }} className="flex min-h-9 items-center gap-2 py-1.5 text-sm text-ink hover:bg-canvas">
                                <span className="shrink-0 font-medium tabular-nums text-cobalt-deep">{citation.number}</span>
                                <span className="min-w-0 flex-1 truncate text-pebble">{citation.label ?? ""}</span>
                                <span className="shrink-0 text-xs text-pebble">{m.recordTypes[citation.recordType] ?? citation.recordType}</span>
                              </Link>
                            ))}
                          </div>
                        </div>
                      ) : null}
                      {turn.proposal ? (
                        <DraftCard
                          proposal={turn.proposal}
                          tenantId={ask.tenantId ?? ""}
                          entityId={ask.entityId ?? ""}
                          docked={docked}
                          onReview={reviewProposal}
                        />
                      ) : null}
                    </div>
                  </div>
                ) : null}
              </div>
            ))}
          </div>
        )}
        {ask.working ? (
          <div className="mt-4">
            <div className="h-0.5 overflow-hidden rounded-full bg-cobalt-wash">
              <div className="h-full w-1/3 animate-pulse rounded-full bg-cobalt motion-reduce:animate-none motion-reduce:w-full" />
            </div>
            <span role="status" className="sr-only">{m.working}</span>
          </div>
        ) : null}
      </div>

      <footer className="shrink-0 border-t border-hairline p-3">
        <label htmlFor="ask-athera-composer" className="sr-only">{m.composerLabel}</label>
        {file ? (
          <div className="mb-2 flex items-center gap-1.5 rounded-[8px] border border-cobalt-line bg-cobalt-wash px-2 py-1 text-xs font-medium text-ink">
            <Paperclip className="h-3.5 w-3.5 shrink-0" strokeWidth={1.75} aria-hidden="true" />
            <span className="min-w-0 flex-1 truncate">{file.name}</span>
            <button
              type="button"
              aria-label={replaceToken(m.removeAttachment, "file", file.name)}
              onClick={() => setFile(null)}
              className="inline-flex h-5 w-5 shrink-0 items-center justify-center rounded-sm text-pebble hover:text-ink"
            >
              <X className="h-3.5 w-3.5" strokeWidth={1.75} aria-hidden="true" />
            </button>
          </div>
        ) : null}
        {attachError ? (
          <p role="alert" className="mb-2 text-xs text-danger">{attachError}</p>
        ) : null}
        <div className="flex items-end gap-2">
          {ask.canAttach ? (
            <>
              <input
                ref={fileInputRef}
                type="file"
                accept="application/pdf"
                className="hidden"
                aria-hidden="true"
                tabIndex={-1}
                onChange={(event) => {
                  pickFile(event.target.files?.[0] ?? null);
                  event.target.value = "";
                }}
              />
              <button
                type="button"
                aria-label={m.attach}
                title={m.attach}
                disabled={ask.working}
                onClick={() => fileInputRef.current?.click()}
                className="inline-flex h-8 w-8 shrink-0 items-center justify-center rounded-full text-pebble hover:bg-canvas hover:text-ink disabled:opacity-50"
              >
                <Paperclip className="h-4 w-4" strokeWidth={1.75} aria-hidden="true" />
              </button>
            </>
          ) : null}
          <textarea
            ref={composerRef}
            id="ask-athera-composer"
            value={draft}
            maxLength={4000}
            rows={1}
            disabled={ask.working}
            placeholder={m.composerPlaceholder}
            onChange={(event) => setDraft(event.target.value)}
            onKeyDown={(event) => {
              if (event.key === "Enter" && !event.shiftKey) {
                event.preventDefault();
                void submit();
              }
            }}
            className="max-h-26 min-h-9.5 flex-1 resize-none rounded-sm border border-control bg-surface px-3 py-2 text-sm text-ink placeholder:overflow-hidden placeholder:text-ellipsis placeholder:whitespace-nowrap placeholder:text-faint disabled:opacity-60"
          />
          <button type="button" aria-label={m.send} disabled={ask.working || (draft.trim().length === 0 && !file)} onClick={() => void submit()} className="inline-flex h-8 w-8 shrink-0 items-center justify-center rounded-full bg-cobalt text-white hover:bg-cobalt-deep disabled:opacity-50">
            <ArrowUp className="h-4 w-4" strokeWidth={1.75} aria-hidden="true" />
          </button>
        </div>
        <div className="mt-2 flex items-center justify-between gap-2 text-xs text-pebble">
          <p className="min-w-0 flex-1">{m.footnote}</p>
          {remaining < 200 ? <span className="tabular-nums">{replaceToken(m.charsLeft, "count", remaining)}</span> : null}
        </div>
      </footer>
    </aside>
  );

  return (
    <>
      {!docked ? <div aria-hidden="true" onClick={close} className="fixed inset-0 z-40 bg-night/32 dark:bg-night/70" /> : null}
      {panel}
    </>
  );
}
