"use client";

import { useLocale } from "@/lib/i18n/LocaleProvider";
import type { SupportedLocale } from "@/lib/i18n/messages";

export function LocaleToggle({ vertical = false }: { vertical?: boolean }) {
  const { locale, setLocale, t } = useLocale();

  const options: { value: SupportedLocale; short: string; label: string }[] = [
    { value: "id-ID", short: "ID", label: "Bahasa Indonesia" },
    { value: "en-US", short: "EN", label: "English" },
  ];

  return (
    <div
      className={`inline-flex rounded-sm border border-hairline bg-surface p-[3px] ${
        vertical ? "flex-col items-stretch" : "items-center"
      }`}
      role="group"
      aria-label={t.localeLabel}
    >
      {options.map((opt) => {
        const active = locale === opt.value;
        return (
          <button
            key={opt.value}
            type="button"
            onClick={() => setLocale(opt.value)}
            aria-label={opt.label}
            aria-pressed={active}
            className={`min-h-9 min-w-10 rounded-xs px-2.5 text-xs font-semibold transition-colors ${
              active ? "bg-cobalt-wash text-ink" : "text-pebble hover:text-ink"
            }`}
          >
            {opt.short}
          </button>
        );
      })}
    </div>
  );
}
