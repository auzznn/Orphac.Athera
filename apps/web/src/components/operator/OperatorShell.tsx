"use client";

import React, { useEffect, useState } from "react";
import Link from "next/link";
import { usePathname, useRouter } from "next/navigation";
import { Activity, Building2, Lock, LogOut, UserCog, Users } from "lucide-react";
import { ApiProblemError, CurrentUserResponse, fetchCurrentUser, logoutSession } from "@/lib/api/client";
import { OPERATOR_MESSAGES } from "@/lib/i18n/operatorMessages";
import { useLocale } from "@/lib/i18n/LocaleProvider";

export function OperatorShell({ children }: { children: React.ReactNode }) {
  const router = useRouter();
  const pathname = usePathname();
  const { locale } = useLocale();
  const copy = OPERATOR_MESSAGES[locale];
  const [user, setUser] = useState<CurrentUserResponse | null>(null);
  const [loading, setLoading] = useState(true);
  const [signingOut, setSigningOut] = useState(false);
  const [signOutError, setSignOutError] = useState<string | null>(null);

  useEffect(() => {
    let active = true;
    fetchCurrentUser()
      .then((current) => {
        if (!active) return;
        if (!current) {
          router.replace("/login");
          return;
        }
        setUser(current);
      })
      .catch((err) => {
        if (!active) return;
        const problem = err as Partial<ApiProblemError>;
        if (problem.status === 401) router.replace("/login");
      })
      .finally(() => {
        if (active) setLoading(false);
      });
    return () => {
      active = false;
    };
  }, [router]);

  async function handleSignOut() {
    if (signingOut) return;
    setSigningOut(true);
    setSignOutError(null);
    try {
      await logoutSession();
      router.replace("/login");
      router.refresh();
    } catch {
      setSignOutError(copy.shell.signOutError);
      setSigningOut(false);
    }
  }

  if (loading) {
    return (
      <div className="flex min-h-dvh items-center justify-center bg-canvas px-4 text-sm text-pebble">
        {copy.shell.loading}
      </div>
    );
  }

  if (!user?.isOperator) {
    return (
      <div className="flex min-h-dvh items-center justify-center bg-canvas px-4 py-10">
        <section className="w-full max-w-xl rounded-md border border-hairline bg-surface p-6">
          <div className="flex items-start gap-3">
            <span className="inline-flex h-9 w-9 shrink-0 items-center justify-center rounded-sm bg-warn-wash text-warn">
              <Lock className="h-4 w-4" strokeWidth={1.75} aria-hidden="true" />
            </span>
            <div>
              <h1 className="font-display text-2xl font-medium tracking-[-0.02em] text-ink">
                {copy.common.forbiddenTitle}
              </h1>
              <p className="mt-2 text-sm leading-relaxed text-pebble">{copy.common.forbiddenBody}</p>
            </div>
          </div>
        </section>
      </div>
    );
  }

  const navItems = [
    { href: "/operator", label: copy.shell.partners, icon: Building2 },
    { href: "/operator/users", label: copy.shell.users, icon: Users },
    { href: "/operator/team", label: copy.shell.team, icon: UserCog },
    { href: "/operator/activity", label: copy.shell.activity, icon: Activity },
  ];

  function navActive(href: string) {
    return href === "/operator"
      ? pathname === "/operator" || pathname.startsWith("/operator/partners")
      : pathname.startsWith(href);
  }

  return (
    <div className="min-h-dvh bg-canvas text-ink">
      <a href="#main-content" className="sr-only focus:not-sr-only focus:absolute focus:left-3 focus:top-3 focus:z-50 focus:rounded-sm focus:bg-ink focus:px-3 focus:py-2 focus:text-sm focus:text-canvas">
        {copy.shell.skipToMain}
      </a>
      <div className="grid min-h-dvh grid-cols-1 md:grid-cols-[16rem_minmax(0,1fr)]">
        <aside className="hidden w-64 shrink-0 flex-col border-r border-hairline bg-surface md:flex">
          <div className="border-b border-hairline px-5 py-5">
            <div className="flex flex-wrap items-center gap-2">
              <h1 className="font-display text-xl font-medium tracking-[-0.02em] text-ink">{copy.shell.title}</h1>
              <span className="inline-flex h-[22px] items-center rounded-full bg-warn-wash px-2 text-xs font-medium text-warn">{copy.shell.eyebrow}</span>
            </div>
          </div>
          <nav aria-label={copy.shell.navLabel} className="flex-1 space-y-1 px-3 py-4">
            {navItems.map((item) => {
              const active = navActive(item.href);
              const Icon = item.icon;
              return (
                <Link
                  key={item.href}
                  href={item.href}
                  aria-current={active ? "page" : undefined}
                  className={`flex min-h-10 items-center gap-2.5 rounded-sm px-3 text-sm font-medium ${
                    active ? "bg-hover text-ink" : "text-pebble hover:bg-hover hover:text-ink"
                  }`}
                >
                  <Icon className="h-4 w-4" strokeWidth={1.75} aria-hidden="true" />
                  {item.label}
                </Link>
              );
            })}
          </nav>
          <div className="border-t border-hairline px-4 py-4">
            <p className="text-xs leading-relaxed text-pebble">{copy.shell.internalNotice}</p>
            <div className="mt-4 flex items-center gap-2">
              <Link
                href="/profile"
                className="flex min-w-0 flex-1 items-center gap-2 rounded-sm px-2 py-1.5 hover:bg-hover"
                title={copy.shell.profile}
              >
                <span className="inline-flex h-7 w-7 shrink-0 items-center justify-center rounded-full bg-inkline text-[10px] font-semibold text-canvas">
                  {user.displayName.slice(0, 2).toUpperCase()}
                </span>
                <span className="min-w-0">
                  <span className="block truncate text-[13px] font-semibold text-ink">{user.displayName}</span>
                  <span className="block truncate text-xs text-pebble">{user.email}</span>
                </span>
              </Link>
              <button
                type="button"
                onClick={() => void handleSignOut()}
                disabled={signingOut}
                title={copy.shell.signOut}
                className="inline-flex h-8 w-8 shrink-0 items-center justify-center rounded-sm text-pebble hover:bg-hover hover:text-ink disabled:opacity-60"
              >
                <LogOut className="h-4 w-4" strokeWidth={1.75} aria-hidden="true" />
                <span className="sr-only">{signingOut ? copy.shell.signingOut : copy.shell.signOut}</span>
              </button>
            </div>
            {signOutError ? <p role="alert" className="mt-2 text-xs text-danger">{signOutError}</p> : null}
          </div>
        </aside>

        <div className="flex min-w-0 flex-1 flex-col overflow-hidden">
          <header className="sticky top-0 z-20 border-b border-hairline bg-surface md:hidden">
            <div className="flex h-14 items-center justify-between gap-3 px-4">
              <div className="flex items-center gap-2">
                <p className="text-sm font-semibold text-ink">{copy.shell.title}</p>
                <span className="inline-flex h-[20px] items-center rounded-full bg-warn-wash px-2 text-[11px] font-medium text-warn">{copy.shell.eyebrow}</span>
              </div>
              <div className="flex items-center gap-1">
                <Link
                  href="/profile"
                  title={copy.shell.profile}
                  className="inline-flex h-9 w-9 items-center justify-center rounded-sm text-pebble hover:bg-hover hover:text-ink"
                >
                  <span className="inline-flex h-6 w-6 items-center justify-center rounded-full bg-inkline text-[9px] font-semibold text-canvas">
                    {user.displayName.slice(0, 2).toUpperCase()}
                  </span>
                  <span className="sr-only">{copy.shell.profile}</span>
                </Link>
                <button
                  type="button"
                  onClick={() => void handleSignOut()}
                  disabled={signingOut}
                  className="inline-flex h-9 w-9 items-center justify-center rounded-sm text-pebble hover:bg-hover hover:text-ink disabled:opacity-60"
                  title={copy.shell.signOut}
                >
                  <LogOut className="h-4 w-4" strokeWidth={1.75} aria-hidden="true" />
                  <span className="sr-only">{copy.shell.signOut}</span>
                </button>
              </div>
            </div>
            <nav aria-label={copy.shell.navLabel} className="flex gap-1 overflow-x-auto px-3 pb-2">
              {navItems.map((item) => {
                const active = navActive(item.href);
                return (
                  <Link
                    key={item.href}
                    href={item.href}
                    aria-current={active ? "page" : undefined}
                    className={`min-h-9 whitespace-nowrap rounded-full px-3 py-2 text-sm font-medium ${
                      active ? "bg-ink text-canvas" : "text-pebble hover:bg-hover hover:text-ink"
                    }`}
                  >
                    {item.label}
                  </Link>
                );
              })}
            </nav>
          </header>
          <main id="main-content" className="min-w-0 flex-1 px-4 py-5 sm:px-6 md:px-8 md:py-7">
            {children}
          </main>
        </div>
      </div>
    </div>
  );
}
