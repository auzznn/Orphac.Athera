"use client";

import React, { useCallback, useEffect, useRef, useState } from "react";
import { fetchSecurityEvents, type SecurityEventItemResponse } from "@/lib/api/client";
import { useLocale } from "@/lib/i18n/LocaleProvider";
import { formatJakartaDateTime } from "@/lib/i18n/messages";
import { SETTINGS_MESSAGES } from "@/lib/i18n/settingsMessages";

type LoadState = "loading" | "ready" | "error";

export function ActivityPanel() {
  const { locale } = useLocale();
  const st = SETTINGS_MESSAGES[locale];
  const mounted = useRef(true);

  const [state, setState] = useState<LoadState>("loading");
  const [events, setEvents] = useState<SecurityEventItemResponse[]>([]);

  useEffect(() => {
    mounted.current = true;
    return () => {
      mounted.current = false;
    };
  }, []);

  const load = useCallback(async () => {
    try {
      const list = await fetchSecurityEvents();
      if (!mounted.current) return;
      setEvents(list.events.slice(0, 50));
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

  return (
    <section
      className="rounded-md border border-hairline bg-surface p-4 sm:p-6"
      aria-labelledby="activity-heading"
    >
      <h2 id="activity-heading" className="text-sm font-semibold text-ink">
        {st.activity.heading}
      </h2>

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
      ) : events.length === 0 ? (
        <p className="mt-4 text-sm text-pebble">{st.activity.none}</p>
      ) : (
        <ul className="mt-4 divide-y divide-hairline">
          {events.map((e, i) => (
            <li key={`${e.eventType}-${e.occurredAtUtc}-${i}`} className="py-3">
              <p className="text-sm font-medium text-ink">
                {st.activity.events[e.eventType] ?? e.eventType}
              </p>
              <p className="mt-0.5 text-xs text-pebble">
                {formatJakartaDateTime(e.occurredAtUtc, locale)}
                {e.ipAddress ? ` · ${e.ipAddress}` : ""}
              </p>
            </li>
          ))}
        </ul>
      )}
    </section>
  );
}
