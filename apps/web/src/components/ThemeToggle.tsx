"use client";

import { useState } from "react";
import { ConfirmDialog } from "@/components/ConfirmDialog";
import { useLocale } from "@/lib/i18n/LocaleProvider";
import { useTheme, type Theme } from "@/lib/theme/ThemeProvider";

export function ThemeToggle() {
  const { theme, setTheme } = useTheme();
  const { t } = useLocale();
  const options: { value: Theme; label: string }[] = [
    { value: "light", label: t.profile.themeLight },
    { value: "dark", label: t.profile.themeDark },
  ];
  const [pending, setPending] = useState<(typeof options)[number] | null>(null);

  return (
    <>
      <div
        className="inline-flex w-fit max-w-full items-center rounded-sm border border-hairline bg-surface p-[3px]"
        role="group"
        aria-label={t.profile.theme}
      >
        {options.map((option) => {
          const active = theme === option.value;
          return (
            <button
              key={option.value}
              type="button"
              onClick={(event) => {
                if (!active) {
                  event.currentTarget.focus();
                  setPending(option);
                }
              }}
              aria-label={option.label}
              aria-pressed={active}
              className={`rounded-xs min-h-11 px-4 text-sm font-semibold transition-colors ${
                active ? "bg-cobalt-wash text-ink" : "text-pebble hover:text-ink"
              }`}
            >
              {option.label}
            </button>
          );
        })}
      </div>
      <ConfirmDialog
        open={pending !== null}
        title={t.profile.switchTheme.replace("{theme}", pending?.label ?? "")}
        description={t.profile.themeScope}
        confirmLabel={t.profile.applyTheme}
        onCancel={() => setPending(null)}
        onConfirm={() => {
          if (pending) setTheme(pending.value);
          setPending(null);
        }}
      />
    </>
  );
}
