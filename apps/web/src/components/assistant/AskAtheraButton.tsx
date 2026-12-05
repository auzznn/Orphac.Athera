"use client";

import { useAssistantMessages } from "@/lib/i18n/assistantMessages";
import { useLocale } from "@/lib/i18n/LocaleProvider";
import { useAskAthera } from "./AskAtheraProvider";
import { AtheraPoint } from "./AtheraPoint";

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
      ref={(node) => ask.registerButton(node)}
      onClick={(event) => (ask.open ? ask.close() : ask.openFrom(event.currentTarget))}
      className={`inline-flex h-8 shrink-0 items-center gap-1.5 whitespace-nowrap rounded-sm border border-line-strong bg-surface px-2 text-[13px] font-medium text-ink shadow-xs hover:bg-panel-hover active:bg-press ${
        ask.open ? "bg-press" : ""
      } ${compact ? "h-9 px-2" : ""}`}
    >
      <AtheraPoint size="sm" />
      <span className={compact ? "sr-only" : ""}>{m.button}</span>
      {!compact ? (
        <kbd aria-hidden="true" className="hidden rounded-[4px] border border-hairline bg-hover px-1 text-[10px] font-medium text-pebble min-[1024px]:inline">
          {isMacLike ? "\u2318" : "Ctrl+"}J
        </kbd>
      ) : null}
    </button>
  );
}
