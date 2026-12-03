"use client";

import { useState } from "react";
import { useLocale } from "@/lib/i18n/LocaleProvider";
import type { SupportedLocale } from "@/lib/i18n/messages";
import { ConfirmDialog } from "@/components/ConfirmDialog";

export function LocaleToggle({
  confirmChange = false,
  vertical = false,
  onNight = false,
}: { confirmChange?: boolean; vertical?: boolean; onNight?: boolean }) {
  const { locale, setLocale, t } = useLocale();

  const options: { value: SupportedLocale; short: string; label: string }[] = [
    { value: "id-ID", short: "ID", label: "Bahasa Indonesia" },
    { value: "en-US", short: "EN", label: "English" },
  ];
  const [pending, setPending] = useState<(typeof options)[number] | null>(null);

  return (
    <>
      <div
        className={`inline-flex w-fit max-w-full rounded-sm border p-[3px] ${
          onNight ? "border-night-line bg-transparent" : "border-hairline bg-surface"
        } ${vertical ? "flex-col items-stretch" : "items-center"}`}
        role="group"
        aria-label={t.localeLabel}
      >
        {options.map((opt) => {
          const active = locale === opt.value;
          return (
            <button
              key={opt.value}
              type="button"
              lang={opt.value}
              onClick={(event) => {
                if (!confirmChange) {
                  setLocale(opt.value);
                  return;
                }
                if (!active) {
                  event.currentTarget.focus();
                  setPending(opt);
                }
              }}
              aria-label={opt.label}
              aria-pressed={active}
              className={`rounded-xs font-semibold transition-colors ${
                confirmChange ? "min-h-11 px-4 text-sm" : "min-h-9 min-w-10 px-2.5 text-xs"
              } ${
                active
                  ? onNight
                    ? "bg-inkline text-canvas"
                    : "bg-cobalt-wash text-ink"
                  : onNight
                    ? "text-faint hover:text-canvas"
                    : "text-pebble hover:text-ink"
              }`}
            >
              {confirmChange ? opt.label : opt.short}
            </button>
          );
        })}
      </div>
      {confirmChange ? (
        <ConfirmDialog
          open={pending !== null}
          title={t.profile.switchLanguage.replace("{language}", pending?.label ?? "")}
          description={t.profile.languageScope}
          confirmLabel={t.profile.applyLanguage}
          onCancel={() => setPending(null)}
          onConfirm={() => {
            if (pending) setLocale(pending.value);
            setPending(null);
          }}
        />
      ) : null}
    </>
  );
}
