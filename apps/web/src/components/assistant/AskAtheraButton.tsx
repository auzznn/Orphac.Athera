"use client";

import { useAssistantMessages } from "@/lib/i18n/assistantMessages";
import { useLocale } from "@/lib/i18n/LocaleProvider";
import { useAskAthera } from "./AskAtheraProvider";

export function AskAtheraButton({ compact = false }: { compact?: boolean }) {
  const { locale } = useLocale();
  const m = useAssistantMessages(locale);
  const ask = useAskAthera();
  if (!ask.entityId || !ask.status?.enabled || !ask.status.canUse) return null;
  const isMacLike =
    typeof navigator !== "undefined" && /mac|iphone|ipad/i.test(navigator.platform ?? "");
  return (
    <button
      type="button"
      data-testid="ask-athera-button"
      aria-expanded={ask.open}
      aria-pressed={ask.open}
      aria-controls="ask-athera-panel"
      aria-label={compact ? m.button : undefined}
      ref={(node) => ask.registerButton(node)}
      onClick={(event) => (ask.open ? ask.close() : ask.openFrom(event.currentTarget))}
      className={`inline-flex h-8 shrink-0 items-center gap-1.5 whitespace-nowrap rounded-sm bg-accent-fill px-2 text-[13px] font-semibold text-white shadow-xs hover:bg-accent-fill-hover active:bg-accent-fill-hover ${
        ask.open ? "bg-accent-fill-hover" : ""
      } ${compact ? "h-9 px-2" : ""}`}
    >
      <span>{compact ? m.buttonShort : m.button}</span>
      {!compact ? (
        <kbd aria-hidden="true" className="hidden rounded-[4px] border border-white/40 bg-white/20 px-1 text-[10px] font-semibold text-white min-[1024px]:inline">
          {isMacLike ? "\u2318" : "Ctrl+"}J
        </kbd>
      ) : null}
    </button>
  );
}
