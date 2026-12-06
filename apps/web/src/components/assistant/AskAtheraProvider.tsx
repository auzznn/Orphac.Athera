"use client";

import React, { createContext, useCallback, useContext, useEffect, useMemo, useRef, useState } from "react";
import { useLocale } from "@/lib/i18n/LocaleProvider";
import {
  assistantApi,
  type AssistantCitationDto,
  type AssistantRating,
  type AssistantRunActivity,
  type AssistantThreadResponse,
  type AssistantProposalSummaryDto,
  type AssistantRecordContextDto,
  type AssistantStatusResponse,
} from "@/lib/api/assistant";
import type { ApiProblemError } from "@/lib/api/client";

export type AssistantErrorKind = "noAccess" | "busy" | "stepLimit" | "unavailable" | "disabled" | "invalid" | "failedTurn";
export type PublishedAssistantRecord = { recordType: string; recordId: string; number: string } | null;
export type AssistantTurn = {
  runId: string;
  question: string;
  answer: string | null;
  citations: AssistantCitationDto[];
  error: AssistantErrorKind | null;
  proposal?: AssistantProposalSummaryDto | null;
  activity?: AssistantRunActivity | null;
  rating?: AssistantRating | null;
  pending?: boolean;
  persisted?: boolean;
  stopped?: boolean;
};

type ActiveRun = {
  controller: AbortController;
  runId: string | null;
  stopping: boolean;
};

type AskAtheraContextValue = {
  status: AssistantStatusResponse | null;
  open: boolean;
  setOpen: (open: boolean) => void;
  openFrom: (trigger: HTMLElement) => void;
  close: () => void;
  registerButton: (element: HTMLElement | null) => void;
  turns: AssistantTurn[];
  working: boolean;
  changingThread: boolean;
  parentThreadId: string | null;
  editedThreadIds: string[];
  actionError: "stopFailed" | "threadFailed" | "editFailed" | null;
  selectThread: (threadId: string) => Promise<void>;
  stop: () => Promise<void>;
  edit: (runId: string, question: string) => Promise<void>;
  rate: (runId: string, rating: AssistantRating) => Promise<void>;
  threadId: string | null;
  record: PublishedAssistantRecord;
  entityName: string;
  tenantId: string | null;
  entityId: string | null;
  send: (question: string, attachment?: { file: File; attachmentId?: string }) => Promise<void>;
  canAttach: boolean;
  updateProposal: (proposalId: string, patch: Partial<AssistantProposalSummaryDto>) => void;
  newConversation: () => void;
  refetchStatus: () => Promise<void>;
};

const AskAtheraContext = createContext<AskAtheraContextValue | null>(null);
const PublishContext = createContext<(record: PublishedAssistantRecord) => void>(() => {});

function storageKey(tenantId: string, entityId: string) {
  return `athera.assistant.thread.${tenantId}.${entityId}`;
}

function errorKind(problem: Partial<ApiProblemError>): AssistantErrorKind {
  if (problem.status === 403) return "noAccess";
  if (problem.status === 409 && problem.errorCode === "assistant_run_in_progress") return "busy";
  if (problem.status === 422 && problem.errorCode === "assistant_step_limit") return "stepLimit";
  if (problem.status === 503 && problem.errorCode === "assistant_disabled") return "disabled";
  if (problem.status === 400) return "invalid";
  return "unavailable";
}

export function AskAtheraProvider({
  tenantId,
  entityId,
  entityName,
  permissions,
  children,
}: {
  tenantId: string | null;
  entityId: string | null;
  entityName: string;
  permissions?: string[];
  children: React.ReactNode;
}) {
  const canAttach = (permissions ?? []).includes("sales.manage");
  const { locale } = useLocale();
  const [status, setStatus] = useState<AssistantStatusResponse | null>(null);
  const [open, setOpen] = useState(false);
  const [turns, setTurns] = useState<AssistantTurn[]>([]);
  const [threadId, setThreadId] = useState<string | null>(null);
  const [working, setWorking] = useState(false);
  const [changingThread, setChangingThread] = useState(false);
  const [parentThreadId, setParentThreadId] = useState<string | null>(null);
  const [editedThreadIds, setEditedThreadIds] = useState<string[]>([]);
  const [actionError, setActionError] = useState<AskAtheraContextValue["actionError"]>(null);
  const activeRun = useRef<ActiveRun | null>(null);
  const loadingThread = useRef<AbortController | null>(null);
  const [record, setRecord] = useState<PublishedAssistantRecord>(null);
  const scopeKey = tenantId && entityId ? `${tenantId}/${entityId}` : null;
  const priorScopeRef = useRef<string | null>(null);
  const triggerRef = useRef<HTMLElement | null>(null);
  const buttonsRef = useRef(new Set<HTMLElement>());

  const registerButton = useCallback((element: HTMLElement | null) => {
    if (element) buttonsRef.current.add(element);
  }, []);

  const openFrom = useCallback((trigger: HTMLElement) => {
    triggerRef.current = trigger;
    setOpen(true);
  }, []);

  const close = useCallback(() => {
    setOpen(false);
    window.setTimeout(() => {
      const visible = (el: HTMLElement) =>
        el.isConnected &&
        (el.offsetParent !== null ||
          el.getClientRects().length > 0 ||
          (window.getComputedStyle(el).display !== "none" && window.getComputedStyle(el).visibility !== "hidden"));
      const preferred = triggerRef.current;
      if (preferred && visible(preferred)) {
        preferred.focus();
        return;
      }
      for (const button of buttonsRef.current) {
        if (visible(button)) {
          button.focus();
          return;
        }
      }
    }, 0);
  }, []);

  const refetchStatus = useCallback(async () => {
    if (!tenantId || !entityId) {
      setStatus(null);
      return;
    }
    try {
      setStatus(await assistantApi(tenantId, entityId).status());
    } catch {
      setStatus(null);
    }
  }, [tenantId, entityId]);

  useEffect(() => {
    // eslint-disable-next-line react-hooks/set-state-in-effect -- asynchronous status synchronization for the active scope
    void refetchStatus();
  }, [refetchStatus]);

  useEffect(() => {
    const onToggle = () => setOpen((prev) => !prev);
    window.addEventListener("athera.toggle-assistant", onToggle);
    return () => window.removeEventListener("athera.toggle-assistant", onToggle);
  }, []);

  const applyThread = useCallback((thread: AssistantThreadResponse) => {
    setThreadId(thread.threadId);
    setParentThreadId(thread.parentThreadId ?? null);
    setEditedThreadIds(thread.editedThreadIds ?? []);
    setTurns(thread.turns.map((turn) => {
      const stopped = turn.status === "CANCELLED" || (turn.status === "FAILED" && turn.errorCode === "cancelled");
      return {
        runId: turn.runId,
        persisted: true,
        question: turn.question,
        answer: turn.answer,
        citations: turn.citations,
        error: !stopped && (turn.status === "FAILED" || turn.status === "RUNNING") ? "failedTurn" : null,
        stopped,
        proposal: turn.proposal,
        activity: turn.activity,
        rating: turn.rating === "helpful" || turn.rating === "unhelpful" ? turn.rating : null,
      };
    }));
  }, []);

  const selectThread = useCallback(async (id: string, restoring = false) => {
    if (!tenantId || !entityId || activeRun.current || loadingThread.current) return;
    const controller = new AbortController();
    loadingThread.current = controller;
    setChangingThread(true);
    setActionError(null);
    const key = storageKey(tenantId, entityId);
    try {
      const thread = await assistantApi(tenantId, entityId).thread(id, controller.signal);
      if (loadingThread.current !== controller) return;
      applyThread(thread);
      window.sessionStorage.setItem(key, thread.threadId);
    } catch (err) {
      if (loadingThread.current !== controller) return;
      if (restoring && (err as Partial<ApiProblemError>).status === 404) {
        window.sessionStorage.removeItem(key);
      } else {
        setActionError("threadFailed");
      }
    } finally {
      if (loadingThread.current === controller) {
        loadingThread.current = null;
        setChangingThread(false);
      }
    }
  }, [tenantId, entityId, applyThread]);

  useEffect(() => {
    if (priorScopeRef.current !== scopeKey) {
      priorScopeRef.current = scopeKey;
      setOpen(false);
      setTurns([]);
      setThreadId(null);
      setParentThreadId(null);
      setEditedThreadIds([]);
      setWorking(false);
      setChangingThread(false);
      setActionError(null);
    }
    if (tenantId && entityId) {
      const stored = window.sessionStorage.getItem(storageKey(tenantId, entityId));
      if (stored) {
        // eslint-disable-next-line react-hooks/set-state-in-effect -- sessionStorage restoration blocks concurrent thread actions
        void selectThread(stored, true);
      }
    }
    return () => {
      activeRun.current?.controller.abort();
      activeRun.current = null;
      loadingThread.current?.abort();
      loadingThread.current = null;
    };
  }, [tenantId, entityId, scopeKey, selectThread]);

  const sendOne = useCallback(async (
    question: string,
    attachment?: { file: File; attachmentId?: string },
    replacesRunId?: string,
  ) => {
    if (!tenantId || !entityId || activeRun.current || loadingThread.current) return;
    const editedIndex = replacesRunId ? turns.findIndex((turn) => turn.runId === replacesRunId) : -1;
    if (replacesRunId && (editedIndex < 0 || !threadId)) return;
    const api = assistantApi(tenantId, entityId);
    const run: ActiveRun = { controller: new AbortController(), runId: null, stopping: false };
    activeRun.current = run;
    const localId = crypto.randomUUID();
    const pending: AssistantTurn = {
      runId: localId,
      question: question || attachment?.file.name || question,
      answer: null,
      citations: [],
      error: null,
      pending: true,
    };
    const updateTurn = (update: (turn: AssistantTurn) => AssistantTurn) => {
      if (activeRun.current === run) {
        setTurns((prev) => prev.map((turn) => turn.runId === localId ? update(turn) : turn));
      }
    };
    const saveThread = (id: string) => {
      setThreadId(id);
      window.sessionStorage.setItem(storageKey(tenantId, entityId), id);
    };

    setWorking(true);
    setActionError(null);
    if (!replacesRunId) setTurns((prev) => [...prev, pending]);

    try {
      let attachmentId = attachment?.attachmentId ?? null;
      if (attachment && !attachmentId) {
        const uploaded = await api.uploadAttachment(attachment.file, run.controller.signal);
        attachmentId = uploaded.attachmentId;
      }
      run.controller.signal.throwIfAborted();
      let currentThreadId = threadId;
      for (let attempt = 0; ; attempt += 1) {
        try {
          const context: AssistantRecordContextDto | null = record
            ? { recordType: record.recordType, recordId: record.recordId }
            : null;
          const result = await api.startRun({
            threadId: currentThreadId,
            message: question,
            locale,
            context,
            attachmentId,
            ...(replacesRunId ? { replacesRunId } : {}),
          }, {
            signal: run.controller.signal,
            onStarted: (started) => {
              if (activeRun.current !== run || run.controller.signal.aborted) return;
              run.runId = started.runId;
              saveThread(started.threadId);
              if (replacesRunId) {
                setTurns((prev) => [...prev.slice(0, editedIndex), pending]);
                setParentThreadId(started.parentThreadId ?? currentThreadId);
                setEditedThreadIds([]);
              }
            },
            onText: (text) => updateTurn((turn) => ({
              ...turn,
              answer: text === null ? null : (turn.answer ?? "") + text,
            })),
          });
          if (activeRun.current !== run) return;
          if ("cancelled" in result) {
            updateTurn((turn) => ({ ...turn, runId: run.runId ?? localId, persisted: Boolean(run.runId), answer: null, pending: false, stopped: true, activity: result.activity }));
          } else {
            const completed = {
              ...pending,
              runId: result.runId,
              persisted: true,
              answer: result.answer,
              pending: false,
              citations: result.citations,
              proposal: result.proposal,
              activity: result.activity,
            };
            if (replacesRunId && !run.runId) {
              setTurns((prev) => [...prev.slice(0, editedIndex), completed]);
              setParentThreadId(currentThreadId);
              setEditedThreadIds([]);
            } else {
              updateTurn(() => completed);
            }
            saveThread(result.threadId);
          }
          return;
        } catch (err) {
          const problem = err as Partial<ApiProblemError>;
          if (!replacesRunId && attempt === 0 && !run.runId &&
            problem.status === 404 && problem.errorCode === "assistant_thread_not_found") {
            currentThreadId = null;
            setThreadId(null);
            setParentThreadId(null);
            setEditedThreadIds([]);
            setTurns([pending]);
            window.sessionStorage.removeItem(storageKey(tenantId, entityId));
            continue;
          }
          throw err;
        }
      }
    } catch (err) {
      if (activeRun.current !== run) return;
      if (run.controller.signal.aborted) {
        updateTurn((turn) => ({ ...turn, runId: run.runId ?? localId, persisted: Boolean(run.runId), answer: null, pending: false, stopped: true }));
      } else {
        const kind = errorKind(err as Partial<ApiProblemError>);
        if (replacesRunId && !run.runId) setActionError("editFailed");
        updateTurn((turn) => ({ ...turn, runId: run.runId ?? localId, persisted: Boolean(run.runId), answer: null, pending: false, error: kind }));
        if (kind === "noAccess") void refetchStatus();
      }
    } finally {
      if (activeRun.current === run) {
        activeRun.current = null;
        setWorking(false);
      }
    }
  }, [tenantId, entityId, record, threadId, turns, locale, refetchStatus]);

  const stop = useCallback(async () => {
    const run = activeRun.current;
    if (!run || run.stopping || !tenantId || !entityId) return;
    run.stopping = true;
    setActionError(null);
    try {
      if (run.runId) await assistantApi(tenantId, entityId).cancel(run.runId);
      if (activeRun.current === run) run.controller.abort();
    } catch (error) {
      if (activeRun.current === run && (error as Partial<ApiProblemError>).status !== 409) {
        setActionError("stopFailed");
      }
    } finally {
      run.stopping = false;
    }
  }, [tenantId, entityId]);

  const edit = useCallback((runId: string, question: string) => sendOne(question, undefined, runId), [sendOne]);

  const rate = useCallback(async (runId: string, rating: AssistantRating) => {
    if (!tenantId || !entityId) return;
    await assistantApi(tenantId, entityId).rate(runId, rating);
    if (priorScopeRef.current === scopeKey) {
      setTurns((prev) => prev.map((turn) => turn.runId === runId ? { ...turn, rating } : turn));
    }
  }, [tenantId, entityId, scopeKey]);

  const updateProposal = useCallback((proposalId: string, patch: Partial<AssistantProposalSummaryDto>) => {
    setTurns((prev) =>
      prev.map((turn) =>
        turn.proposal?.proposalId === proposalId ? { ...turn, proposal: { ...turn.proposal, ...patch } } : turn,
      ),
    );
  }, []);
  const newConversation = useCallback(() => {
    if (activeRun.current || loadingThread.current) return;
    setTurns([]);
    setThreadId(null);
    setParentThreadId(null);
    setEditedThreadIds([]);
    setActionError(null);
    if (tenantId && entityId) window.sessionStorage.removeItem(storageKey(tenantId, entityId));
  }, [tenantId, entityId]);

  const value = useMemo<AskAtheraContextValue>(
    () => ({
      status,
      open,
      setOpen,
      openFrom,
      close,
      registerButton,
      turns,
      working,
      threadId,
      record,
      entityName,
      tenantId,
      entityId,
      send: sendOne,
      changingThread,
      parentThreadId,
      editedThreadIds,
      actionError,
      selectThread,
      stop,
      edit,
      rate,
      canAttach,
      updateProposal,
      newConversation,
      refetchStatus,
    }),
    [status, open, openFrom, close, registerButton, turns, working, threadId, record, entityName, tenantId, entityId, sendOne, changingThread, parentThreadId, editedThreadIds, actionError, selectThread, stop, edit, rate, canAttach, updateProposal, newConversation, refetchStatus],
  );

  return (
    <AskAtheraContext.Provider value={value}>
      <PublishContext.Provider value={setRecord}>{children}</PublishContext.Provider>
    </AskAtheraContext.Provider>
  );
}

export function useAskAtheraOptional(): AskAtheraContextValue | null {
  return useContext(AskAtheraContext);
}

export function useAskAthera(): AskAtheraContextValue {
  const ctx = useContext(AskAtheraContext);
  if (!ctx) throw new Error("useAskAthera must be used inside AskAtheraProvider");
  return ctx;
}

export function usePublishAskAtheraRecord(record: PublishedAssistantRecord): void {
  const publish = useContext(PublishContext);
  const key = record ? `${record.recordType}/${record.recordId}/${record.number}` : "none";
  useEffect(() => {
    publish(record);
    return () => publish(null);
    // eslint-disable-next-line react-hooks/exhaustive-deps
  }, [key, publish]);
}
