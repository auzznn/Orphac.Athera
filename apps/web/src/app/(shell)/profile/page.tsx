"use client";

import { useSessionUser } from "@/components/AppShell";
import { LocaleToggle } from "@/components/LocaleToggle";
import { ThemeToggle } from "@/components/ThemeToggle";
import { AccountSettingsTabs } from "@/components/profile/AccountSettingsTabs";
import { useLocale } from "@/lib/i18n/LocaleProvider";

export default function AccountProfilePage() {
  const user = useSessionUser();
  const { t } = useLocale();

  return (
    <div className="mx-auto max-w-4xl space-y-6">
      <header className="border-b border-hairline pb-4">
        <h1 className="font-display text-2xl font-medium tracking-[-0.02em] text-ink">
          {t.profile.title}
        </h1>
      </header>

      <AccountSettingsTabs>
      <section
        aria-labelledby="profile-identity-heading"
        className="rounded-md border border-hairline bg-surface p-4 sm:p-6"
      >
        <h2 id="profile-identity-heading" className="text-sm font-semibold text-ink">
          {t.profile.identity}
        </h2>
        <dl className="mt-3 space-y-3">
          <div>
            <dt className="text-xs font-semibold text-pebble">{t.shell.fieldUser}</dt>
            <dd className="mt-0.5 break-words text-sm font-medium text-ink">{user.displayName}</dd>
          </div>
          <div>
            <dt className="text-xs font-semibold text-pebble">{t.shell.fieldEmail}</dt>
            <dd className="mt-0.5 break-words text-sm font-medium text-ink">{user.email}</dd>
          </div>
        </dl>
      </section>

      <section
        aria-labelledby="profile-language-heading"
        className="rounded-md border border-hairline bg-surface p-4 sm:p-6"
      >
        <div className="flex flex-col gap-3 sm:flex-row sm:items-center sm:justify-between">
          <div>
            <h2 id="profile-language-heading" className="text-sm font-semibold text-ink">
              {t.profile.language}
            </h2>
            <p className="mt-1 text-xs leading-relaxed text-pebble">{t.profile.languageScope}</p>
          </div>
          <LocaleToggle confirmChange />
        </div>
      </section>
      <section
        aria-labelledby="profile-theme-heading"
        className="rounded-md border border-hairline bg-surface p-4 sm:p-6"
      >
        <div className="flex flex-col gap-3 sm:flex-row sm:items-center sm:justify-between">
          <div>
            <h2 id="profile-theme-heading" className="text-sm font-semibold text-ink">
              {t.profile.theme}
            </h2>
            <p className="mt-1 text-xs leading-relaxed text-pebble">{t.profile.themeScope}</p>
          </div>
          <ThemeToggle />
        </div>
      </section>
      </AccountSettingsTabs>
    </div>
  );
}
