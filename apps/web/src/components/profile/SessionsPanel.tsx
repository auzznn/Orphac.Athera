"use client";

import React, { useCallback, useEffect, useRef, useState } from "react";
import { useRouter } from "next/navigation";
import {
  ApiProblemError,
  fetchAuthSessions,
  revokeAuthSession,
  revokeOtherSessions,
  setCsrfToken,
  type AuthSessionItemResponse,
} from "@/lib/api/client";
import { useLocale } from "@/lib/i18n/LocaleProvider";
import { formatJakartaDateTime } from "@/lib/i18n/messages";
import { SETTINGS_MESSAGES } from "@/lib/i18n/settingsMessages";
import { ConfirmDialog } from "@/components/ConfirmDialog";

type LoadState = "loading" | "ready" | "error";

export function SessionsPanel() {
  const { locale } = useLocale();
  const st = SETTINGS_MESSAGES[locale];
  const router = useRouter();
  const mounted = useRef(true);

  const [state, setState] = useState<LoadState>("loading");
  const [sessions, setSessions] = useState<AuthSessionItemResponse[]>([]);
  const [notice, setNotice] = useState<string | null>(null);
  const [pendingRevoke, setPendingRevoke] = useState<AuthSessionItemResponse | null>(null);
  const [revokeOthersOpen, setRevokeOthersOpen] = useState(false);
  const [busy, setBusy] = useState(false);

  useEffect(() => {
    mounted.current = true;
    return () => {
      mounted.current = false;
    };
  }, []);

  const load = useCallback(async () => {
    try {
      const list = await fetchAuthSessions();
      if (!mounted.current) return;
      setSessions(list.sessions);
      setState("ready");
    } catch {
      if (!mounted.current) return;
      setState("error");
    }
  }, []);

  const retry = useCallback(() => {
    setState("loading");
    void load();
  }, [load]);

  useEffect(() => {
    void Promise.resolve().then(load);
  }, [load]);

  function friendlyError(e: unknown): string {
    const code = (e as ApiProblemError)?.errorCode;
    return st.errors[code ?? "unknown"] ?? st.errors.unknown;
  }

  async function confirmRevoke() {
    const target = pendingRevoke;
    setPendingRevoke(null);
    if (!target) return;
    setBusy(true);
    try {
      // The "current" handle can rotate (e.g. after step-up) while the list
      // was open — re-resolve it so we revoke the live session, not a stale id.
      let targetId = target.sessionId;
      if (target.isCurrent) {
        const current = (await fetchAuthSessions()).sessions.find((s) => s.isCurrent);
        if (!current) {
          if (mounted.current) {
            setNotice(st.errors.unknown);
            void load();
          }
          return;
        }
        targetId = current.sessionId;
      }
      const revoked = await revokeAuthSession(targetId);
      if (target.isCurrent) {
        if (!revoked) {
          if (mounted.current) setNotice(st.errors.unknown);
          return;
        }
        setCsrfToken(null);
        router.replace("/login");
        return;
      }
      if (!mounted.current) return;
      if (revoked) {
        setSessions((prev) => prev.filter((s) => s.sessionId !== targetId));
        setNotice(null);
      } else {
        setNotice(st.errors.unknown);
        void load();
      }
    } catch (e) {
      if (!mounted.current) return;
      setNotice(friendlyError(e));
    } finally {
      if (mounted.current) setBusy(false);
    }
  }

  async function confirmRevokeOthers() {
    setRevokeOthersOpen(false);
    setBusy(true);
    try {
      await revokeOtherSessions();
      if (!mounted.current) return;
      setSessions((prev) => prev.filter((s) => s.isCurrent));
      setNotice(null);
    } catch (e) {
      if (!mounted.current) return;
      setNotice(friendlyError(e));
    } finally {
      if (mounted.current) setBusy(false);
    }
  }

  const others = sessions.filter((s) => !s.isCurrent);

  return (
    <section
      className="rounded-md border border-hairline bg-surface p-4 sm:p-6"
      aria-labelledby="sessions-heading"
    >
      <div className="flex flex-wrap items-center justify-between gap-3">
        <h2 id="sessions-heading" className="text-sm font-semibold text-ink">
          {st.sessions.heading}
        </h2>
        {state === "ready" && others.length > 0 ? (
          <button
            type="button"
            onClick={() => setRevokeOthersOpen(true)}
            disabled={busy}
            className="inline-flex min-h-11 items-center rounded-sm border border-hairline bg-surface px-4 text-sm font-semibold text-ink hover:bg-canvas disabled:opacity-60"
          >
            {st.sessions.revokeOthersConfirm}
          </button>
        ) : null}
      </div>

      {notice ? (
        <div role="alert" className="mt-3 rounded-sm bg-danger-wash px-3.5 py-3 text-sm text-danger">
          {notice}
        </div>
      ) : null}

      {state === "loading" ? (
        <p className="mt-4 text-sm text-pebble">{st.loading}</p>
      ) : state === "error" ? (
        <div className="mt-4 flex items-center gap-3">
          <p className="text-sm text-danger">{st.loadFailed}</p>
          <button
            type="button"
            onClick={retry}
            className="inline-flex min-h-11 items-center rounded-sm border border-hairline bg-surface px-4 text-sm font-semibold text-ink hover:bg-canvas"
          >
            {st.retry}
          </button>
        </div>
      ) : sessions.length === 0 ? (
        <p className="mt-4 text-sm text-pebble">{st.sessions.none}</p>
      ) : (
        <ul className="mt-4 divide-y divide-hairline">
          {sessions.map((s) => (
            <li
              key={s.sessionId}
              className="flex flex-wrap items-start justify-between gap-3 py-3.5"
            >
              <div className="min-w-0 flex-1 space-y-1">
                <div className="flex flex-wrap items-center gap-2">
                  {s.isCurrent ? (
                    <span className="rounded-sm bg-ok-wash px-2 py-0.5 text-xs font-medium text-ok">
                      {st.sessions.current}
                    </span>
                  ) : null}
                </div>
                <p className="break-words text-sm text-ink">
                  <span className="text-pebble">{st.sessions.device}:</span>{" "}
                  {s.userAgent ?? "—"}
                </p>
                <p className="text-sm text-ink">
                  <span className="text-pebble">{st.sessions.ip}:</span> {s.ipAddress ?? "—"}
                </p>
                <p className="text-sm text-ink">
                  <span className="text-pebble">{st.sessions.lastSeen}:</span>{" "}
                  {formatJakartaDateTime(s.lastSeenAtUtc, locale)}
                </p>
                <p className="text-sm text-ink">
                  <span className="text-pebble">{st.sessions.expires}:</span>{" "}
                  {formatJakartaDateTime(s.absoluteExpiryUtc, locale)}
                </p>
              </div>
              <button
                type="button"
                onClick={() => setPendingRevoke(s)}
                disabled={busy}
                className="inline-flex min-h-11 items-center rounded-sm border border-hairline bg-surface px-4 text-sm font-semibold text-danger hover:bg-danger-wash disabled:opacity-60"
              >
                {st.sessions.revokeConfirm}
              </button>
            </li>
          ))}
        </ul>
      )}

      <ConfirmDialog
        open={pendingRevoke !== null}
        title={st.sessions.revokeTitle}
        description={
          pendingRevoke?.isCurrent ? st.sessions.revokeCurrentBody : st.sessions.revokeBody
        }
        confirmLabel={st.sessions.revokeConfirm}
        onCancel={() => setPendingRevoke(null)}
        onConfirm={() => void confirmRevoke()}
      />
      <ConfirmDialog
        open={revokeOthersOpen}
        title={st.sessions.revokeOthersTitle}
        description={st.sessions.revokeOthersBody}
        confirmLabel={st.sessions.revokeOthersConfirm}
        onCancel={() => setRevokeOthersOpen(false)}
        onConfirm={() => void confirmRevokeOthers()}
      />
    </section>
  );
}
