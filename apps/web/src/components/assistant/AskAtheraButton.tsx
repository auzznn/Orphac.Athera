"use client";

import { useAssistantMessages } from "@/lib/i18n/assistantMessages";
import { useLocale } from "@/lib/i18n/LocaleProvider";
import { useAskAthera } from "./AskAtheraProvider";

export function AskAtheraButton({ compact = false }: { compact?: boolean }) {
  const { locale } = useLocale();
  const m = useAssistantMessages(locale);
  const ask = useAskAthera();
  if (!ask.entityId || !ask.status?.enabled || !ask.status.canUse) return null;
  return (
    <button
      type="button"
      data-testid="ask-athera-button"
      aria-expanded={ask.open}
      aria-controls="ask-athera-panel"
      ref={(node) => ask.registerButton(node)}
      onClick={(event) => (ask.open ? ask.close() : ask.openFrom(event.currentTarget))}
      className={`inline-flex min-h-9 items-center gap-1.5 rounded-sm border border-hairline bg-surface px-2.5 text-sm font-medium text-ink hover:bg-canvas ${compact ? "ml-auto" : ""}`}
    >
      <>
        {/* eslint-disable-next-line @next/next/no-img-element */}
        <img src="/brand/athera-mark-small.svg" alt="" width={17} height={17} className="dark:hidden" />
        {/* eslint-disable-next-line @next/next/no-img-element */}
        <img src="/brand/athera-mark-small-night.svg" alt="" width={17} height={17} className="hidden dark:block" />
      </>
      <span>{m.button}</span>
    </button>
  );
}
