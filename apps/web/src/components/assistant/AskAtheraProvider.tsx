"use client";

import React, { createContext, useCallback, useContext, useEffect, useMemo, useRef, useState } from "react";
import { useLocale } from "@/lib/i18n/LocaleProvider";
import {
  assistantApi,
  type AssistantCitationDto,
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
  threadId: string | null;
  record: PublishedAssistantRecord;
  entityName: string;
  tenantId: string | null;
  entityId: string | null;
  send: (question: string) => Promise<void>;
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
  children,
}: {
  tenantId: string | null;
  entityId: string | null;
  entityName: string;
  children: React.ReactNode;
}) {
  const { locale } = useLocale();
  const [status, setStatus] = useState<AssistantStatusResponse | null>(null);
  const [open, setOpen] = useState(false);
  const [turns, setTurns] = useState<AssistantTurn[]>([]);
  const [threadId, setThreadId] = useState<string | null>(null);
  const [working, setWorking] = useState(false);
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
    if (!tenantId || !entityId || !scopeKey) {
      priorScopeRef.current = scopeKey;
      // eslint-disable-next-line react-hooks/set-state-in-effect -- reset conversation synchronously when scope is absent
      setStatus(null);
       
      setOpen(false);
       
      setTurns([]);
       
      setThreadId(null);
      return;
    }
    if (priorScopeRef.current && priorScopeRef.current !== scopeKey) {
       
      setOpen(false);
       
      setTurns([]);
       
      setThreadId(null);
    }
    priorScopeRef.current = scopeKey;

    const key = storageKey(tenantId, entityId);
    const stored = window.sessionStorage.getItem(key);
    if (!stored) return;
    let active = true;
    assistantApi(tenantId, entityId)
      .thread(stored)
      .then((thread) => {
        if (!active) return;
        setThreadId(thread.threadId);
        setTurns(
          thread.turns.map((turn) => ({
            runId: turn.runId,
            question: turn.question,
            answer: turn.answer,
            citations: turn.citations,
            error: turn.status === "FAILED" ? "failedTurn" : null,
          })),
        );
      })
      .catch((problem: Partial<ApiProblemError>) => {
        if (problem.status === 404) window.sessionStorage.removeItem(key);
      });
    return () => {
      active = false;
    };
  }, [tenantId, entityId, scopeKey]);

  const sendOne = useCallback(
    async (question: string, retryAsNew: boolean) => {
      if (!tenantId || !entityId) return;
      const localId = crypto.randomUUID();
      setTurns((prev) => [...prev, { runId: localId, question, answer: null, citations: [], error: null }]);
      setWorking(true);
      let currentThreadId = retryAsNew ? null : threadId;
      for (let attempt = 0; attempt < 2; attempt += 1) {
        try {
          const context: AssistantRecordContextDto | null = record
            ? { recordType: record.recordType, recordId: record.recordId }
            : null;
          const result = await assistantApi(tenantId, entityId).startRun({
            threadId: currentThreadId,
            message: question,
            locale,
            context,
          });
          setThreadId(result.threadId);
          window.sessionStorage.setItem(storageKey(tenantId, entityId), result.threadId);
          setTurns((prev) =>
            prev.map((turn) =>
              turn.runId === localId
                ? { runId: result.runId, question, answer: result.answer, citations: result.citations, error: null }
                : turn,
            ),
          );
          setWorking(false);
          return;
        } catch (err) {
          const problem = err as Partial<ApiProblemError>;
          if (
            attempt === 0 &&
            !retryAsNew &&
            problem.status === 404 &&
            problem.errorCode === "assistant_thread_not_found"
          ) {
            currentThreadId = null;
            setThreadId(null);
            window.sessionStorage.removeItem(storageKey(tenantId, entityId));
            continue;
          }
          const kind = errorKind(problem);
          setTurns((prev) => prev.map((turn) => (turn.runId === localId ? { ...turn, error: kind } : turn)));
          if (kind === "noAccess") void refetchStatus();
          setWorking(false);
          return;
        }
      }
      setWorking(false);
    },
    [tenantId, entityId, record, threadId, locale, refetchStatus],
  );

  const send = useCallback((question: string) => sendOne(question, false), [sendOne]);
  const newConversation = useCallback(() => {
    setTurns([]);
    setThreadId(null);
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
      send,
      newConversation,
      refetchStatus,
    }),
    [status, open, openFrom, close, registerButton, turns, working, threadId, record, entityName, tenantId, entityId, send, newConversation, refetchStatus],
  );

  return (
    <AskAtheraContext.Provider value={value}>
      <PublishContext.Provider value={setRecord}>{children}</PublishContext.Provider>
    </AskAtheraContext.Provider>
  );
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
