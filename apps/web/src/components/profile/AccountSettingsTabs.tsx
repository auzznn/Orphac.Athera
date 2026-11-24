"use client";

import React, { useRef, useState } from "react";
import { useLocale } from "@/lib/i18n/LocaleProvider";
import { SETTINGS_MESSAGES } from "@/lib/i18n/settingsMessages";
import { ActivityPanel } from "./ActivityPanel";
import { AuthenticationPanel } from "./AuthenticationPanel";
import { SessionsPanel } from "./SessionsPanel";

export type AccountSettingsTab = "profile" | "authentication" | "sessions" | "activity";

const TABS: AccountSettingsTab[] = ["profile", "authentication", "sessions", "activity"];

export function AccountSettingsTabs({ children }: { children: React.ReactNode }) {
  const { locale } = useLocale();
  const st = SETTINGS_MESSAGES[locale];
  const [tab, setTab] = useState<AccountSettingsTab>("profile");
  const tabRefs = useRef<(HTMLButtonElement | null)[]>([]);

  function onTabKeyDown(event: React.KeyboardEvent<HTMLButtonElement>, index: number) {
    let next = -1;
    if (event.key === "ArrowRight" || event.key === "ArrowDown") {
      next = (index + 1) % TABS.length;
    } else if (event.key === "ArrowLeft" || event.key === "ArrowUp") {
      next = (index - 1 + TABS.length) % TABS.length;
    } else if (event.key === "Home") {
      next = 0;
    } else if (event.key === "End") {
      next = TABS.length - 1;
    }

    if (next >= 0) {
      event.preventDefault();
      setTab(TABS[next]);
      tabRefs.current[next]?.focus();
    }
  }

  return (
    <div>
      <div
        role="tablist"
        aria-label={st.tabs.label}
        className="flex flex-wrap gap-x-1 border-b border-hairline"
      >
        {TABS.map((id, index) => (
          <button
            key={id}
            ref={(el) => {
              tabRefs.current[index] = el;
            }}
            type="button"
            role="tab"
            id={`account-tab-${id}`}
            aria-selected={tab === id}
            aria-controls={`account-panel-${id}`}
            tabIndex={tab === id ? 0 : -1}
            onClick={() => setTab(id)}
            onKeyDown={(e) => onTabKeyDown(e, index)}
            className={`-mb-px min-h-11 border-b-2 px-3.5 text-sm font-medium transition-colors ${
              tab === id
                ? "border-cobalt text-ink"
                : "border-transparent text-pebble hover:text-ink"
            }`}
          >
            {st.tabs[id]}
          </button>
        ))}
      </div>
      <div
        role="tabpanel"
        id={`account-panel-${tab}`}
        aria-labelledby={`account-tab-${tab}`}
        className="pt-6"
      >
        {tab === "profile" ? (
          <div className="space-y-6">{children}</div>
        ) : tab === "authentication" ? (
          <AuthenticationPanel />
        ) : tab === "sessions" ? (
          <SessionsPanel />
        ) : (
          <ActivityPanel />
        )}
      </div>
    </div>
  );
}
