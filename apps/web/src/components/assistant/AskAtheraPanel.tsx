"use client";

import React, { useCallback, useEffect, useRef, useState, useSyncExternalStore } from "react";
import Link from "next/link";
import {
  AlertCircle,
  ArrowUp,
  ArrowUpRight,
  Building2,
  Check,
  Copy,
  FileText,
  MessageSquarePlus,
  Paperclip,
  Plus,
  X,
} from "lucide-react";
import { useLocale } from "@/lib/i18n/LocaleProvider";
import { useAssistantMessages } from "@/lib/i18n/assistantMessages";
import { useSessionUser } from "@/components/sessionUser";
import { useRouter } from "next/navigation";
import { useAskAthera, type AssistantErrorKind } from "./AskAtheraProvider";
import { DraftCard } from "./AssistantDraftCard";
import { AtheraPoint } from "./AtheraPoint";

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
      const media = window.matchMedia("(min-width: 1280px)");
      media.addEventListener("change", callback);
      return () => media.removeEventListener("change", callback);
    },
    () => window.matchMedia("(min-width: 1280px)").matches,
    () => false,
  );
}

function CopyAnswerButton({ text, copyLabel, copiedLabel }: { text: string; copyLabel: string; copiedLabel: string }) {
  const [copied, setCopied] = useState(false);
  const timerRef = useRef<number | null>(null);
  useEffect(() => () => {
    if (timerRef.current !== null) window.clearTimeout(timerRef.current);
  }, []);
  async function copy() {
    if (!navigator.clipboard?.writeText) return;
    try {
      await navigator.clipboard.writeText(text);
      setCopied(true);
      if (timerRef.current !== null) window.clearTimeout(timerRef.current);
      timerRef.current = window.setTimeout(() => setCopied(false), 1500);
    } catch {
      // clipboard denied: silently keep the action inert
    }
  }
  if (!text) return null;
  return (
    <button
      type="button"
      onClick={() => void copy()}
      aria-label={copied ? copiedLabel : copyLabel}
      title={copied ? copiedLabel : copyLabel}
      className="inline-flex h-7 w-7 items-center justify-center rounded-xs text-pebble hover:bg-hover hover:text-ink"
    >
      {copied ? (
        <Check className="h-3.5 w-3.5" strokeWidth={1.75} aria-hidden="true" />
      ) : (
        <Copy className="h-3.5 w-3.5" strokeWidth={1.75} aria-hidden="true" />
      )}
    </button>
  );
}

export function AskAtheraPanel() {
  const docked = useDocked();
  const ask = useAskAthera();
  const { locale } = useLocale();
  const m = useAssistantMessages(locale);
  const sessionUser = useSessionUser();
  const [draft, setDraft] = useState("");
  const [file, setFile] = useState<File | null>(null);
  const [attachError, setAttachError] = useState<string | null>(null);
  const fileInputRef = useRef<HTMLInputElement | null>(null);
  const router = useRouter();
  const panelRef = useRef<HTMLElement | null>(null);
  const composerRef = useRef<HTMLTextAreaElement | null>(null);
  const messagesRef = useRef<HTMLDivElement | null>(null);
  const lastAnswerRef = useRef<HTMLDivElement | null>(null);
  const pendingScrollRef = useRef(false);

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

  const reducedMotion = useSyncExternalStore(
    (callback) => {
      const media = window.matchMedia("(prefers-reduced-motion: reduce)");
      media.addEventListener("change", callback);
      return () => media.removeEventListener("change", callback);
    },
    () => window.matchMedia("(prefers-reduced-motion: reduce)").matches,
    () => false,
  );

  useEffect(() => {
    if (typeof messagesRef.current?.scrollTo !== "function") return;
    if (pendingScrollRef.current && lastAnswerRef.current) {
      pendingScrollRef.current = false;
      lastAnswerRef.current.scrollIntoView({
        block: "start",
        behavior: reducedMotion ? "auto" : "smooth",
      });
      return;
    }
    messagesRef.current.scrollTo({ top: messagesRef.current.scrollHeight });
  }, [ask.turns, ask.working, reducedMotion]);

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
    pendingScrollRef.current = true;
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

  const askedQuestions = new Set(ask.turns.map((turn) => turn.question.trim()));
  const followUps = examples.filter((example) => !askedQuestions.has(example)).slice(0, 2);

  const recordScopeLabel = ask.record
    ? ask.record.recordType === "PURCHASE_ORDER"
      ? replaceToken(m.scopePurchaseOrder, "number", ask.record.number)
      : ask.record.recordType === "SALES_ORDER"
        ? replaceToken(m.scopeSalesOrder, "number", ask.record.number)
        : `${m.recordTypes[ask.record.recordType] ?? ask.record.recordType} ${ask.record.number}`
    : null;

  const scopePillLabel = ask.record?.number ?? ask.entityName;

  const panel = (
    <aside
      ref={panelRef}
      id="ask-athera-panel"
      aria-label={m.title}
      role={!docked ? "dialog" : undefined}
      aria-modal={!docked ? true : undefined}
      className={
        docked
          ? "flex h-full w-[360px] shrink-0 flex-col overflow-hidden rounded-lg border border-hairline bg-surface shadow-xs"
          : "fixed bottom-2 right-2 top-2 z-50 flex w-[min(420px,calc(100vw-16px))] flex-col overflow-hidden rounded-lg border border-hairline bg-surface shadow-drawer"
      }
    >
      <header className="flex h-12 shrink-0 items-center gap-2 border-b border-hairline px-3">
        <AtheraPoint breathing={ask.working} />
        <h2 className="min-w-0 flex-1 truncate text-sm font-semibold text-ink">{m.title}</h2>
        <button type="button" aria-label={m.newConversation} title={m.newConversation} onClick={ask.newConversation} className="inline-flex h-7 w-7 items-center justify-center rounded-xs text-pebble hover:bg-hover hover:text-ink">
          <Plus className="h-4 w-4" strokeWidth={1.75} aria-hidden="true" />
        </button>
        <button type="button" aria-label={m.close} onClick={close} className="inline-flex h-7 w-7 items-center justify-center rounded-xs text-pebble hover:bg-hover hover:text-ink">
          <X className="h-4 w-4" strokeWidth={1.75} aria-hidden="true" />
        </button>
      </header>

      <div className="flex h-11 shrink-0 items-center gap-1.5 overflow-x-auto border-b border-hairline px-4">
        <span className="shrink-0 text-xs text-pebble">{m.contextLabel}</span>
        <span className="inline-flex h-[22px] shrink-0 items-center gap-1 rounded-full bg-hover px-2 text-xs font-medium tabular-nums text-ink">
          <Building2 className="h-3 w-3 shrink-0 text-pebble" strokeWidth={1.75} aria-hidden="true" />
          <span className="max-w-[120px] truncate">{ask.entityName}</span>
        </span>
        {ask.record && recordScopeLabel ? (
          <Link
            href={evidenceHref(base, { recordType: ask.record.recordType, recordId: ask.record.recordId })}
            onClick={() => { if (!docked) ask.setOpen(false); }}
            className="inline-flex h-[22px] shrink-0 items-center gap-1 rounded-full bg-hover px-2 text-xs font-medium tabular-nums text-ink hover:bg-press"
          >
            <FileText className="h-3 w-3 shrink-0 text-pebble" strokeWidth={1.75} aria-hidden="true" />
            <span className="max-w-[140px] truncate">{ask.record.number}</span>
          </Link>
        ) : null}
      </div>

      <div ref={messagesRef} className="min-h-0 flex-1 overflow-y-auto px-4 py-4">
        {ask.turns.length === 0 ? (
          <div>
            <p className="text-sm font-semibold text-ink">
              {(() => {
                const firstName = sessionUser.displayName.trim().split(/\s+/)[0] ?? "";
                if (ask.record) {
                  const template = firstName ? m.emptyTitleRecord : m.emptyTitleRecordNoName;
                  return replaceToken(replaceToken(template, "number", ask.record.number), "name", firstName);
                }
                return firstName
                  ? replaceToken(m.emptyTitleEntity, "name", firstName)
                  : m.emptyTitleEntityNoName;
              })()}
            </p>
            <p className="mt-1.5 text-[13px] leading-relaxed text-pebble">{replaceToken(m.emptyLead, "entity", ask.entityName)}</p>
            <h3 className="mt-5 text-xs font-medium text-pebble">{m.suggestionsHeading}</h3>
            <div className="mt-2 space-y-1.5">
              {examples.slice(0, 3).map((example) => (
                <button
                  key={example}
                  type="button"
                  onClick={() => void submit(example)}
                  className="flex min-h-9 w-full items-center gap-2 rounded-sm border border-hairline bg-surface px-3 py-2 text-left text-[13px] text-ink hover:border-line-strong hover:bg-hover"
                >
                  <span className="min-w-0 flex-1">{example}</span>
                  <ArrowUpRight className="h-3.5 w-3.5 shrink-0 text-pebble" strokeWidth={1.75} aria-hidden="true" />
                </button>
              ))}
            </div>
          </div>
        ) : (
          <div className="space-y-5">
            {ask.turns.map((turn, turnIndex) => {
              const isLast = turnIndex === ask.turns.length - 1;
              return (
                <div key={turn.runId} ref={isLast ? lastAnswerRef : undefined}>
                  <div className="flex justify-end">
                    <p className="max-w-[85%] whitespace-pre-wrap rounded-lg rounded-br-[4px] bg-ink px-3 py-2 text-[13.5px] leading-relaxed text-canvas">{turn.question}</p>
                  </div>
                  {turn.error ? (
                    <div role="alert" className="mt-2 flex items-start gap-2.5 rounded-sm bg-danger-wash px-3 py-2 text-[13px] text-danger">
                      <AlertCircle className="mt-0.5 h-4 w-4 shrink-0" strokeWidth={1.75} aria-hidden="true" />
                      <div><p>{m.errors[turn.error]}</p>
                      {RETRYABLE.has(turn.error) ? (
                        <button type="button" onClick={() => void submit(turn.question)} className="mt-2 h-7 rounded-sm border border-line-strong bg-surface px-2.5 text-xs font-medium text-ink shadow-xs hover:bg-panel-hover">
                          {m.askAgain}
                        </button>
                      ) : null}</div>
                    </div>
                  ) : turn.answer ? (
                    <div className="mt-3">
                      <div className="flex items-center gap-1.5">
                        <AtheraPoint size="sm" />
                        <span className="text-xs font-semibold text-pebble">Athera</span>
                        <span className="ml-auto flex items-center">
                          <CopyAnswerButton text={turn.answer} copyLabel={m.copyAnswer} copiedLabel={m.copied} />
                          <button
                            type="button"
                            aria-label={m.followUp}
                            title={m.followUp}
                            onClick={() => composerRef.current?.focus()}
                            className="inline-flex h-7 w-7 items-center justify-center rounded-xs text-pebble hover:bg-hover hover:text-ink"
                          >
                            <MessageSquarePlus className="h-3.5 w-3.5" strokeWidth={1.75} aria-hidden="true" />
                          </button>
                        </span>
                      </div>
                      <p className="mt-2 whitespace-pre-wrap text-[13.5px] leading-relaxed text-ink">{turn.answer}</p>
                      {turn.citations.length > 0 ? (
                        <div className="mt-3">
                          <h3 className="flex items-center gap-1.5 text-xs font-medium text-pebble">
                            {m.sourcesHeading}
                            <span className="inline-flex h-4 min-w-4 items-center justify-center rounded-full bg-hover px-1 text-[10px] font-medium tabular-nums text-pebble">
                              {turn.citations.length}
                            </span>
                          </h3>
                          <div className="mt-1.5 divide-y divide-hairline rounded-sm border border-hairline">
                            {turn.citations.map((citation, citationIndex) => (
                              <Link
                                key={`${citation.recordType}-${citation.recordId}`}
                                href={evidenceHref(base, citation)}
                                onClick={() => { if (!docked) ask.setOpen(false); }}
                                className="flex min-h-9 items-center gap-2 px-2 py-1.5 text-[13px] text-ink hover:bg-hover"
                              >
                                <span className="inline-flex h-[18px] w-[18px] shrink-0 items-center justify-center rounded-2xs bg-hover text-[11px] font-semibold tabular-nums text-pebble">
                                  {citationIndex + 1}
                                </span>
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
                      {isLast && !ask.working && followUps.length > 0 ? (
                        <div className="mt-3 flex flex-wrap gap-1.5">
                          {followUps.map((followUp) => (
                            <button
                              key={followUp}
                              type="button"
                              onClick={() => void submit(followUp)}
                              className="inline-flex h-7 max-w-full items-center rounded-full border border-line-strong bg-surface px-2.5 text-xs text-ink hover:bg-hover"
                            >
                              <span className="truncate">{followUp}</span>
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
        )}
        {ask.working ? (
          <div className="mt-4 flex items-center gap-1.5">
            <AtheraPoint size="sm" breathing />
            <span className="text-xs font-semibold text-pebble">Athera</span>
            <span role="status" className="sr-only">{m.working}</span>
          </div>
        ) : null}
      </div>

      <footer className="shrink-0 px-3 pb-3 pt-1">
        <label htmlFor="ask-athera-composer" className="sr-only">{m.composerLabel}</label>
        {file ? (
          <div className="mb-2 flex items-center gap-1.5 rounded-full bg-hover px-2 py-1 text-xs font-medium text-ink">
            <Paperclip className="h-3.5 w-3.5 shrink-0" strokeWidth={1.75} aria-hidden="true" />
            <span className="min-w-0 flex-1 truncate">{file.name}</span>
            <button
              type="button"
              aria-label={replaceToken(m.removeAttachment, "file", file.name)}
              onClick={() => setFile(null)}
              className="inline-flex h-5 w-5 shrink-0 items-center justify-center rounded-xs text-pebble hover:text-ink"
            >
              <X className="h-3.5 w-3.5" strokeWidth={1.75} aria-hidden="true" />
            </button>
          </div>
        ) : null}
        {attachError ? (
          <p role="alert" className="mb-2 text-xs text-danger">{attachError}</p>
        ) : null}
        <div className="rounded-lg border border-control bg-surface shadow-sm">
          <div className="flex items-center gap-1 px-2 pt-1.5">
            <span className="inline-flex h-[20px] max-w-[70%] items-center rounded-full bg-hover px-2 text-[11px] font-medium tabular-nums text-pebble">
              <span className="truncate">{scopePillLabel}</span>
            </span>
          </div>
          <div className="flex items-end gap-1.5 px-2 pb-2 pt-1">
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
                  className="inline-flex h-7 w-7 shrink-0 items-center justify-center rounded-xs text-pebble hover:bg-hover hover:text-ink disabled:opacity-50"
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
              className="max-h-26 min-h-7 flex-1 resize-none bg-transparent py-1 text-[13px] text-ink outline-none placeholder:overflow-hidden placeholder:text-ellipsis placeholder:whitespace-nowrap placeholder:text-faint disabled:opacity-60"
            />
            <button
              type="button"
              aria-label={m.send}
              disabled={ask.working || (draft.trim().length === 0 && !file)}
              onClick={() => void submit()}
              className={`inline-flex h-7 w-7 shrink-0 items-center justify-center rounded-full ${
                ask.working || (draft.trim().length === 0 && !file)
                  ? "bg-silt text-pebble"
                  : "bg-accent-fill text-white hover:bg-accent-fill-hover"
              }`}
            >
              <ArrowUp className="h-4 w-4" strokeWidth={1.75} aria-hidden="true" />
            </button>
          </div>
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
      {!docked ? <div aria-hidden="true" onClick={close} className="fixed inset-0 z-40 bg-ink/24 dark:bg-night/70" /> : null}
      {panel}
    </>
  );
}
