"use client";

import React, { useCallback, useEffect, useRef, useState, useSyncExternalStore } from "react";
import Link from "next/link";
import {
  AlertCircle,
  ArrowDown,
  ArrowUp,
  ArrowUpRight,
  Building2,
  Check,
  ChevronRight,
  Copy,
  FileText,
  Info,
  Paperclip,
  Pencil,
  Plus,
  RotateCcw,
  Square,
  ThumbsDown,
  ThumbsUp,
  X,
} from "lucide-react";
import { useLocale } from "@/lib/i18n/LocaleProvider";
import type { AssistantRating } from "@/lib/api/assistant";
import { useAssistantMessages, type AssistantMessages } from "@/lib/i18n/assistantMessages";
import { useSessionUser } from "@/components/sessionUser";
import { useRouter } from "next/navigation";
import { useAskAthera, type AssistantErrorKind, type AssistantTurn } from "./AskAtheraProvider";
import { DraftCard } from "./AssistantDraftCard";
import { AtheraPoint } from "./AtheraPoint";
import { AssistantAnswer } from "./AssistantAnswer";

const RETRYABLE = new Set<AssistantErrorKind>(["busy", "unavailable"]);

function replaceToken(template: string, key: string, value: string | number) {
  return template.replaceAll(`{${key}}`, String(value));
}

function firstSentence(text: string) {
  let end = text.length;
  for (const token of [". ", "? ", "! "]) {
    const index = text.indexOf(token);
    if (index >= 0) end = Math.min(end, index + 1);
  }
  const newline = text.indexOf("\n");
  if (newline >= 0) end = Math.min(end, newline);
  return text.slice(0, end).trim().slice(0, 160).trimEnd();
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

function useReducedMotion() {
  return useSyncExternalStore(
    (callback) => {
      const media = window.matchMedia("(prefers-reduced-motion: reduce)");
      media.addEventListener("change", callback);
      return () => media.removeEventListener("change", callback);
    },
    () => window.matchMedia("(prefers-reduced-motion: reduce)").matches,
    () => false,
  );
}

function CopyMessageButton({ text, copyLabel, copiedLabel }: { text: string; copyLabel: string; copiedLabel: string }) {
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
      timerRef.current = window.setTimeout(() => setCopied(false), 2000);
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

function WaitingDots({ reducedMotion, label }: { reducedMotion: boolean; label: string }) {
  const dotClass = reducedMotion
    ? "athera-waiting-dot athera-waiting-dot-static h-[5px] w-[5px] rounded-full bg-pebble"
    : "athera-waiting-dot h-[5px] w-[5px] rounded-full bg-pebble";
  return (
    <div className="flex h-7 items-center gap-2">
      <span className="flex items-center gap-1" aria-hidden="true">
        <span className={dotClass} />
        <span className={dotClass} />
        <span className={dotClass} />
      </span>
      <span role="status" className="sr-only">{label}</span>
    </div>
  );
}

function ResponseRating({ turn, m, rate }: {
  turn: AssistantTurn;
  m: AssistantMessages;
  rate: (runId: string, rating: AssistantRating) => Promise<void>;
}) {
  const [saving, setSaving] = useState(false);
  const [failed, setFailed] = useState(false);
  async function save(rating: AssistantRating) {
    setSaving(true);
    setFailed(false);
    try {
      await rate(turn.runId, rating);
    } catch {
      setFailed(true);
    } finally {
      setSaving(false);
    }
  }

  return (
    <>
      {([
        { value: "helpful", label: m.helpful, Icon: ThumbsUp },
        { value: "unhelpful", label: m.unhelpful, Icon: ThumbsDown },
      ] as const).map(({ value, label, Icon }) => (
        <button
          key={value}
          type="button"
          aria-label={label}
          title={label}
          aria-pressed={turn.rating === value}
          aria-disabled={saving || Boolean(turn.rating)}
          onClick={() => { if (!saving && !turn.rating) void save(value); }}
          className="inline-flex h-7 w-7 items-center justify-center rounded-xs text-pebble hover:bg-hover hover:text-ink aria-pressed:bg-hover aria-pressed:text-ink aria-disabled:cursor-default"
        >
          <Icon className="h-3.5 w-3.5" strokeWidth={1.75} aria-hidden="true" />
        </button>
      ))}
      {turn.rating ? <span role="status" className="sr-only">{m.ratingSaved}</span> : null}
      {failed ? <span role="alert" className="ml-1 text-xs text-danger">{m.ratingFailed}</span> : null}
    </>
  );
}

function ResponseActivity({ turn, m, locale }: {
  turn: AssistantTurn;
  m: AssistantMessages;
  locale: string;
}) {
  if (!turn.activity) return null;
  const { elapsedMilliseconds, steps } = turn.activity;
  const seconds = new Intl.NumberFormat(locale, { maximumFractionDigits: 1 });
  const summary = replaceToken(replaceToken(m.responseActivity, "unit", m.secondsUnit), "seconds", seconds.format(elapsedMilliseconds / 1000));
  if (!steps.length) return <p className="mb-2 text-xs text-pebble">{summary}</p>;
  return (
    <details className="group/activity mb-2 text-xs text-pebble">
      <summary className="flex min-h-7 w-fit cursor-pointer list-none items-center gap-1 rounded-xs pr-1 hover:text-ink">
        <ChevronRight className="h-3.5 w-3.5 group-open/activity:rotate-90" aria-hidden="true" />
        {summary}
      </summary>
      <ol className="mt-1 space-y-1 border-l border-hairline py-1 pl-3">
        {steps.map(({ kind, offsetMilliseconds }, index) => (
          <li key={index} className="flex gap-2">
            <span>{m.activityStep[kind] ?? m.activityStep.record}</span>
            <span className="shrink-0 tabular-nums">+{seconds.format(offsetMilliseconds / 1000)} {m.secondsUnit}</span>
          </li>
        ))}
      </ol>
    </details>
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
  const [editingTurnIndex, setEditingTurnIndex] = useState<number | null>(null);
  const [editText, setEditText] = useState("");
  const [articleNav, setArticleNav] = useState({ total: 0, index: -1 });
  const [awayFromBottom, setAwayFromBottom] = useState(false);
  const [messagesViewportHeight, setMessagesViewportHeight] = useState(0);
  const fileInputRef = useRef<HTMLInputElement | null>(null);
  const router = useRouter();
  const panelRef = useRef<HTMLElement | null>(null);
  const composerRef = useRef<HTMLTextAreaElement | null>(null);
  const editTextRef = useRef<HTMLTextAreaElement | null>(null);
  const messagesRef = useRef<HTMLDivElement | null>(null);
  const lastTurnRef = useRef<HTMLDivElement | null>(null);
  const articleRefs = useRef<(HTMLElement | null)[]>([]);
  const pendingScrollRef = useRef(false);
  const focusAfterStop = useRef(false);
  const busy = ask.working || ask.changingThread;

  useEffect(() => {
    if (!busy && focusAfterStop.current) {
      focusAfterStop.current = false;
      composerRef.current?.focus();
    }
  }, [busy]);

  const resize = useCallback(() => {
    const el = composerRef.current;
    if (!el) return;
    el.style.height = "0px";
    el.style.height = `${Math.min(Math.max(el.scrollHeight, 38), 160)}px`;
  }, []);

  const resizeEdit = useCallback(() => {
    const el = editTextRef.current;
    if (!el) return;
    el.style.height = "0px";
    el.style.height = `${Math.min(Math.max(el.scrollHeight, 72), 160)}px`;
  }, []);

  useEffect(() => {
    if (!ask.open || ask.changingThread) return;
    const id = window.setTimeout(() => composerRef.current?.focus(), 0);
    return () => window.clearTimeout(id);
  }, [ask.open, ask.changingThread]);

  useEffect(() => resize(), [draft, resize]);
  useEffect(() => resizeEdit(), [editText, editingTurnIndex, resizeEdit]);

  const reducedMotion = useReducedMotion();

  useEffect(() => {
    if (editingTurnIndex === null) return;
    const id = window.setTimeout(() => {
      editTextRef.current?.focus();
      editTextRef.current?.select();
    }, 0);
    return () => window.clearTimeout(id);
  }, [editingTurnIndex]);

  const updateScrollState = useCallback(() => {
    const el = messagesRef.current;
    if (!el) return;
    setAwayFromBottom(el.scrollHeight - el.scrollTop - el.clientHeight > 80);
  }, []);

  useEffect(() => {
    updateScrollState();
  }, [ask.turns, ask.working, updateScrollState]);

  useEffect(() => {
    const update = () => {
      setMessagesViewportHeight(messagesRef.current?.clientHeight ?? 0);
      updateScrollState();
    };
    update();
    window.addEventListener("resize", update);
    return () => window.removeEventListener("resize", update);
  }, [ask.open, ask.turns.length, updateScrollState]);

  useEffect(() => {
    if (!pendingScrollRef.current) return;
    pendingScrollRef.current = false;
    const container = messagesRef.current;
    const target = lastTurnRef.current;
    if (!container || !target || typeof container.scrollTo !== "function") return;
    const top = container.scrollTop + target.getBoundingClientRect().top - container.getBoundingClientRect().top - 16;
    container.scrollTo({ top: Math.max(0, top), behavior: reducedMotion ? "auto" : "smooth" });
  }, [ask.turns, reducedMotion]);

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
        panelRef.current.querySelectorAll<HTMLElement>('a[href],button:not([disabled]),textarea:not([disabled]),[tabindex="0"]'),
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

  const totalMessages = ask.turns.length * 2;
  if (articleNav.total !== totalMessages) {
    setArticleNav({ total: totalMessages, index: totalMessages > 0 ? totalMessages - 1 : -1 });
  }
  const activeArticleIndex = articleNav.index;

  if (!ask.open || !ask.entityId || !ask.status?.enabled || !ask.status.canUse) return null;

  const base = `/w/${ask.tenantId}/${ask.entityId}`;
  const examples = [...m.examples];
  if (ask.record?.recordType === "PURCHASE_ORDER") examples.unshift(m.examplePurchaseOrder);
  if (ask.record?.recordType === "SALES_ORDER") examples.unshift(m.exampleSalesOrder);
  const remaining = 4000 - draft.length;

  async function submit(question = draft) {
    const text = question.trim();
    if ((!text && !file) || busy || text.length > 4000) return;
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

  function messagePosition(index: number) {
    return replaceToken(replaceToken(m.messagePosition, "n", index + 1), "total", totalMessages);
  }

  function focusArticle(index: number) {
    setArticleNav({ total: totalMessages, index });
    articleRefs.current[index]?.focus();
  }

  function onArticleKeyDown(event: React.KeyboardEvent<HTMLElement>, index: number) {
    if (event.currentTarget !== event.target) return;
    if (event.key !== "ArrowUp" && event.key !== "ArrowDown") return;
    event.preventDefault();
    const next = event.key === "ArrowUp" ? Math.max(0, index - 1) : Math.min(totalMessages - 1, index + 1);
    focusArticle(next);
  }

  function articleProps(index: number) {
    return {
      "aria-label": messagePosition(index),
      tabIndex: index === activeArticleIndex ? 0 : -1,
      ref: (node: HTMLElement | null) => {
        articleRefs.current[index] = node;
      },
      onFocus: () => setArticleNav({ total: totalMessages, index }),
      onKeyDown: (event: React.KeyboardEvent<HTMLElement>) => onArticleKeyDown(event, index),
      className: "group rounded-sm outline-none",
    };
  }

  function beginEdit(turnIndex: number, question: string) {
    setEditingTurnIndex(turnIndex);
    setEditText(question);
  }

  function cancelEdit() {
    setEditingTurnIndex(null);
    setEditText("");
  }

  async function saveEdit() {
    if (editingTurnIndex === null) return;
    const text = editText.trim();
    const original = ask.turns[editingTurnIndex];
    if (!original || !text || text === original.question.trim() || busy) return;
    cancelEdit();
    pendingScrollRef.current = true;
    await ask.edit(original.runId, text);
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

  function renderError(turn: AssistantTurn) {
    if (!turn.error) return null;
    return (
      <div role="alert" className="mt-2 flex items-start gap-2.5 rounded-sm bg-danger-wash px-3 py-2 text-[13px] text-danger">
        <AlertCircle className="mt-0.5 h-4 w-4 shrink-0" strokeWidth={1.75} aria-hidden="true" />
        <div><p>{m.errors[turn.error]}</p>
        {RETRYABLE.has(turn.error) ? (
          <button type="button" onClick={() => void submit(turn.question)} className="mt-2 h-7 rounded-sm border border-line-strong bg-surface px-2.5 text-xs font-medium text-ink shadow-xs hover:bg-panel-hover">
            {m.askAgain}
          </button>
        ) : null}</div>
      </div>
    );
  }

  function renderAnswerContent(turn: AssistantTurn, isLast: boolean) {
    if (turn.pending) {
      return turn.answer
        ? <p className="whitespace-pre-wrap break-words text-[14px] leading-[1.6] text-ink">{turn.answer}</p>
        : <WaitingDots reducedMotion={reducedMotion} label={m.working} />;
    }
    const activity = <ResponseActivity turn={turn} m={m} locale={locale} />;
    if (turn.error) return <>{activity}{renderError(turn)}</>;
    if (turn.stopped) return <>{activity}<p role="status" className="text-xs text-pebble">{m.stopped}</p></>;
    if (!turn.answer) return null;
    return (
      <>
        {activity}
        <AssistantAnswer answer={turn.answer} />
        <div
          role="toolbar"
          aria-label={m.messageActions}
          className={`mt-2 flex items-center gap-0.5 transition-opacity ${
            isLast
              ? "opacity-100"
              : "athera-message-actions opacity-0 group-hover:opacity-100 group-focus-within:opacity-100"
          }`}
        >
          <CopyMessageButton text={turn.answer} copyLabel={m.copyMessage} copiedLabel={m.copied} />
          <button
            type="button"
            aria-label={m.askAgain}
            title={m.askAgain}
            onClick={() => void submit(turn.question)}
            className="inline-flex h-7 w-7 items-center justify-center rounded-xs text-pebble hover:bg-hover hover:text-ink"
          >
            <RotateCcw className="h-3.5 w-3.5" strokeWidth={1.75} aria-hidden="true" />
          </button>
          <ResponseRating key={turn.runId} turn={turn} m={m} rate={ask.rate} />
        </div>
        {turn.citations.length > 0 ? (
          <div className="mt-3">
            <h3 className="flex items-center gap-1.5 text-xs font-medium text-pebble">
              {m.sourcesHeading}
              <span className="inline-flex h-4 min-w-4 items-center justify-center rounded-full bg-hover px-1 text-[10px] font-medium tabular-nums text-pebble">
                {turn.citations.length}
              </span>
            </h3>
            <div className="mt-1.5 divide-y divide-hairline overflow-hidden rounded-sm border border-hairline bg-raised">
              {turn.citations.map((citation, citationIndex) => (
                <Link
                  key={`${citation.recordType}-${citation.recordId}`}
                  href={evidenceHref(base, citation)}
                  onClick={() => { if (!docked) ask.setOpen(false); }}
                  className="flex min-h-9 items-center gap-2 px-2 py-1.5 text-[13px] text-ink hover:bg-raised-hover"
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
      </>
    );
  }

  function renderUserMessage(turn: AssistantTurn, turnIndex: number) {
    if (editingTurnIndex === turnIndex) {
      const original = turn.question.trim();
      const changed = editText.trim().length > 0 && editText.trim() !== original;
      return (
        <div className="ml-auto w-full max-w-[85%]">
          <textarea
            ref={editTextRef}
            value={editText}
            rows={2}
            maxLength={4000}
            aria-label={m.editMessage}
            onChange={(event) => setEditText(event.target.value)}
            onKeyDown={(event) => {
              if (event.key === "Escape") {
                event.preventDefault();
                event.stopPropagation();
                cancelEdit();
              } else if (event.key === "Enter" && (event.ctrlKey || event.metaKey)) {
                event.preventDefault();
                void saveEdit();
              }
            }}
            className="min-h-18 w-full resize-none rounded-lg border-2 border-accent-fill bg-raised px-4 py-3 text-[13.5px] leading-relaxed text-ink outline-none"
          />
          <div className="mt-2 flex items-center justify-end gap-2 text-[13px]">
            <span
              tabIndex={0}
              role="img"
              aria-label={m.editHint}
              title={m.editHint}
              className="inline-flex h-6 w-6 items-center justify-center rounded-full text-pebble"
            >
              <Info className="h-3.5 w-3.5" strokeWidth={1.75} aria-hidden="true" />
            </span>
            <button type="button" onClick={cancelEdit} className="h-7 rounded-xs px-2 font-medium text-pebble hover:bg-hover hover:text-ink">
              {m.cancelEdit}
            </button>
            <button
              type="button"
              disabled={!changed || busy}
              onClick={() => void saveEdit()}
              className="h-7 rounded-xs px-2 font-semibold text-ink hover:bg-hover disabled:cursor-not-allowed disabled:text-faint disabled:hover:bg-transparent"
            >
              {m.saveEdit}
            </button>
          </div>
        </div>
      );
    }
    return (
      <>
        <div className="flex justify-end">
          <p className="max-w-[85%] whitespace-pre-wrap rounded-lg bg-raised px-4 py-3 text-[13.5px] leading-relaxed text-ink">{turn.question}</p>
        </div>
        <div
          role="toolbar"
          aria-label={m.messageActions}
          className="athera-message-actions mt-1 flex justify-end gap-0.5 opacity-0 transition-opacity group-hover:opacity-100 group-focus-within:opacity-100"
        >
          <CopyMessageButton text={turn.question} copyLabel={m.copyMessage} copiedLabel={m.copied} />
          <button
            type="button"
            aria-label={m.editMessage}
            disabled={busy || !turn.persisted}
            title={m.editMessage}
            onClick={() => beginEdit(turnIndex, turn.question)}
            className="inline-flex h-7 w-7 items-center justify-center rounded-xs text-pebble hover:bg-hover hover:text-ink"
          >
            <Pencil className="h-3.5 w-3.5" strokeWidth={1.75} aria-hidden="true" />
          </button>
        </div>
      </>
    );
  }

  const composerBlock = (
    <>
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
      <div className="rounded-lg bg-raised shadow-drawer">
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
                disabled={busy}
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
            disabled={busy}
            placeholder={m.composerPlaceholder}
            onChange={(event) => setDraft(event.target.value)}
            onKeyDown={(event) => {
              if (event.key === "Enter" && !event.shiftKey) {
                event.preventDefault();
                void submit();
              }
            }}
            className="max-h-40 min-h-7 flex-1 resize-none bg-transparent py-1 text-[13px] text-ink outline-none placeholder:overflow-hidden placeholder:text-ellipsis placeholder:whitespace-nowrap placeholder:text-faint disabled:opacity-60"
          />
          <button
            type="button"
            aria-label={ask.working ? m.stop : m.send}
            disabled={ask.changingThread || (!ask.working && draft.trim().length === 0 && !file)}
            onClick={() => {
              if (ask.working) {
                focusAfterStop.current = true;
                void ask.stop();
              } else {
                void submit();
              }
            }}
            className={`inline-flex h-7 w-7 shrink-0 items-center justify-center rounded-full ${
              ask.working
                ? "bg-ink text-surface hover:opacity-80"
                : ask.changingThread || (draft.trim().length === 0 && !file)
                  ? "bg-silt text-pebble"
                  : "bg-accent-fill text-white hover:bg-accent-fill-hover"
            }`}
          >
            {ask.working
              ? <Square className="h-3 w-3 fill-current" aria-hidden="true" />
              : <ArrowUp className="h-4 w-4" strokeWidth={1.75} aria-hidden="true" />}
          </button>
        </div>
      </div>
      <div className="mt-2 flex items-center justify-between gap-2 text-xs text-pebble">
        <p className="min-w-0 flex-1 text-left">{m.footnote}</p>
        {remaining < 200 ? <span className="tabular-nums">{replaceToken(m.charsLeft, "count", remaining)}</span> : null}
      </div>
    </>
  );

  const emptyTitle = (() => {
    const firstName = sessionUser.displayName.trim().split(/\s+/)[0] ?? "";
    if (ask.record) {
      const template = firstName ? m.emptyTitleRecord : m.emptyTitleRecordNoName;
      return replaceToken(replaceToken(template, "number", ask.record.number), "name", firstName);
    }
    return firstName
      ? replaceToken(m.emptyTitleEntity, "name", firstName)
      : m.emptyTitleEntityNoName;
  })();

  const hasTurns = ask.turns.length > 0;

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
        <button type="button" aria-label={m.newConversation} title={m.newConversation} disabled={busy} onClick={() => { cancelEdit(); ask.newConversation(); }} className="inline-flex h-7 w-7 items-center justify-center rounded-xs text-pebble hover:bg-hover hover:text-ink">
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

      {ask.threadId && (ask.parentThreadId || ask.editedThreadIds.length) ? (
        <label className="flex shrink-0 items-center gap-2 border-b border-hairline px-4 py-1.5 text-xs text-pebble">
          {m.conversationVersion}
          <select
            className="min-h-7 min-w-0 rounded-xs border border-hairline bg-surface px-1.5 text-ink"
            value={ask.threadId}
            disabled={busy}
            onChange={(event) => {
              cancelEdit();
              void ask.selectThread(event.target.value);
            }}
          >
            <option value={ask.threadId}>{m.thisVersion}</option>
            {ask.parentThreadId ? <option value={ask.parentThreadId}>{m.earlierVersion}</option> : null}
            {ask.editedThreadIds.map((id, index) =>
              <option key={id} value={id}>{replaceToken(m.editedVersion, "number", index + 1)}</option>
            )}
          </select>
        </label>
      ) : null}
      {ask.actionError ? <p role="alert" className="px-4 pt-2 text-xs text-danger">{m[ask.actionError]}</p> : null}
      <div className="relative min-h-0 flex-1">
        <div ref={messagesRef} aria-busy={ask.changingThread} onScroll={updateScrollState} className="h-full overflow-y-auto px-4 py-4">
          {!hasTurns ? (
            <div className="flex min-h-full flex-col justify-center">
              <div>
                <p className="text-sm font-semibold text-ink">{emptyTitle}</p>
                <p className="mt-1.5 text-[13px] leading-relaxed text-pebble">{replaceToken(m.emptyLead, "entity", ask.entityName)}</p>
              </div>
              <div className="mt-5">{composerBlock}</div>
              <h3 className="mt-5 text-xs font-medium text-pebble">{m.suggestionsHeading}</h3>
              <div className="mt-2 space-y-1.5">
                {examples.slice(0, 3).map((example) => (
                  <button
                    key={example}
                    type="button"
                    onClick={() => void submit(example)}
                    className="flex min-h-9 w-full items-center gap-2 rounded-sm border border-hairline bg-raised px-3 py-2 text-left text-[13px] text-ink hover:border-line-strong hover:bg-raised-hover"
                  >
                    <span className="min-w-0 flex-1">{example}</span>
                    <ArrowUpRight className="h-3.5 w-3.5 shrink-0 text-pebble" strokeWidth={1.75} aria-hidden="true" />
                  </button>
                ))}
              </div>
            </div>
          ) : (
            <div role="feed" aria-label={m.feedLabel}>
              <p className="sr-only">{m.feedHint}</p>
              <div className="space-y-6">
                {ask.turns.map((turn, turnIndex) => {
                  const isLast = turnIndex === ask.turns.length - 1;
                  const userIndex = turnIndex * 2;
                  const answerIndex = userIndex + 1;
                  const responseHeading = turn.answer
                    ? firstSentence(turn.answer)
                    : turn.error
                      ? firstSentence(m.errors[turn.error])
                      : m.working;
                  return (
                    <div
                      key={turnIndex}
                      ref={isLast ? lastTurnRef : undefined}
                      style={isLast && messagesViewportHeight > 0 ? { minHeight: messagesViewportHeight } : undefined}
                      className="space-y-4"
                    >
                      <article {...articleProps(userIndex)}>
                        <h3 className="sr-only">{replaceToken(m.youSaid, "text", turn.question)}</h3>
                        {renderUserMessage(turn, turnIndex)}
                      </article>
                      <article {...articleProps(answerIndex)}>
                        <h3 className="sr-only">{replaceToken(m.atheraResponded, "text", responseHeading)}</h3>
                        {renderAnswerContent(turn, isLast)}
                      </article>
                    </div>
                  );
                })}
              </div>
            </div>
          )}
        </div>
        {hasTurns && awayFromBottom ? (
          <button
            type="button"
            aria-label={m.scrollToLatest}
            title={m.scrollToLatest}
            onClick={() => {
              const el = messagesRef.current;
              if (typeof el?.scrollTo !== "function") return;
              el.scrollTo({ top: el.scrollHeight, behavior: reducedMotion ? "auto" : "smooth" });
            }}
            className="absolute bottom-3 left-1/2 inline-flex h-8 w-8 -translate-x-1/2 items-center justify-center rounded-full border border-line-strong bg-surface text-ink shadow-sm hover:bg-panel-hover"
          >
            <ArrowDown className="h-4 w-4" strokeWidth={1.75} aria-hidden="true" />
          </button>
        ) : null}
      </div>

      {hasTurns ? <footer className="shrink-0 px-3 pb-3 pt-1">{composerBlock}</footer> : null}
    </aside>
  );

  return (
    <>
      {!docked ? <div aria-hidden="true" onClick={close} className="fixed inset-0 z-40 bg-ink/24 dark:bg-night/70" /> : null}
      {panel}
    </>
  );
}
