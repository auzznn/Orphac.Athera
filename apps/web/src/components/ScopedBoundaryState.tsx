"use client";

import Link from "next/link";
import { AlertCircle, ArrowLeft, Lock, RefreshCw } from "lucide-react";
import { ApiProblemError } from "@/lib/api/client";
import { useLocale } from "@/lib/i18n/LocaleProvider";

export function ScopedLoadingSheet() {
  const { t } = useLocale();
  return (
    <div className="mx-auto max-w-5xl rounded-md border border-hairline bg-surface p-6">
      <div className="h-5 w-56 animate-pulse rounded-xs bg-canvas" />
      <p className="mt-3 text-sm text-pebble">{t.entitySheet.loadingEntity}</p>
    </div>
  );
}

export function ScopedBoundaryError({
  problem,
  onRetry,
}: {
  problem: ApiProblemError | null;
  onRetry: () => void;
}) {
  const { t } = useLocale();
  const status = problem?.status ?? 0;
  const isForbidden = status === 403;
  const isNotFound = status === 404;

  return (
    <div className="mx-auto max-w-2xl">
      <section
        role="alert"
        className={`rounded-md border bg-surface p-6 ${
          isForbidden ? "border-hairline" : "border-hairline"
        }`}
      >
        <div className="flex items-start gap-3">
          <span
            className={`inline-flex h-9 w-9 shrink-0 items-center justify-center rounded-sm border ${
              isForbidden
                ? "bg-warn-wash text-warn"
                : "bg-danger-wash text-danger"
            }`}
          >
            {isForbidden ? (
              <Lock className="h-4 w-4" strokeWidth={1.75} aria-hidden="true" />
            ) : (
              <AlertCircle className="h-4 w-4" strokeWidth={1.75} aria-hidden="true" />
            )}
          </span>
          <div className="space-y-2">
            <h1 className="text-base font-semibold text-ink">
              {isForbidden
                ? t.entitySheet.forbiddenTitle
                : isNotFound
                  ? t.entitySheet.unavailableTitle
                  : t.shell.errorHeading}
            </h1>
            <p className="text-sm text-pebble">
              {isForbidden
                ? t.entitySheet.forbiddenBody
                : isNotFound
                  ? t.entitySheet.unavailableBody
                  : problem?.detail ?? t.login.errors.upstream_unavailable}
            </p>
          </div>
        </div>
        <div className="mt-5 flex flex-wrap gap-3 border-t border-hairline pt-4">
          {!isForbidden && !isNotFound ? (
            <button
              type="button"
              onClick={onRetry}
              className="inline-flex min-h-10 items-center gap-2 rounded-sm bg-ink px-3.5 text-sm font-semibold text-canvas hover:bg-inkline"
            >
              <RefreshCw className="h-4 w-4" strokeWidth={1.75} aria-hidden="true" />
              <span>{t.shell.errorRetry}</span>
            </button>
          ) : null}
          <Link
            href="/workspaces"
            className="inline-flex min-h-10 items-center gap-2 rounded-sm border border-hairline bg-surface px-3.5 text-sm font-semibold text-ink hover:bg-canvas"
          >
            <ArrowLeft className="h-4 w-4" strokeWidth={1.75} aria-hidden="true" />
            <span>{t.entitySheet.returnWorkspaces}</span>
          </Link>
        </div>
      </section>
    </div>
  );
}
