import React from "react";
import Link from "next/link";
import { AlertCircle, Lock } from "lucide-react";
import { StatusBadge, type StatusTone } from "@/components/ui/StatusBadge";
import type { OperatorDict } from "@/lib/i18n/operatorMessages";

export function asNumber(value: number | string | null | undefined): number {
  return Number(value ?? 0);
}

export function formatDateTime(value: string | null | undefined, locale: string, empty: string): string {
  if (!value) return empty;
  return new Intl.DateTimeFormat(locale, { dateStyle: "medium", timeStyle: "short" }).format(new Date(value));
}

export function formatDate(value: string | null | undefined, locale: string, empty: string): string {
  if (!value) return empty;
  return new Intl.DateTimeFormat(locale, { dateStyle: "medium" }).format(new Date(value));
}

export function statusTone(status: string | boolean | null | undefined): StatusTone {
  if (status === true) return "ok";
  if (status === false) return "neutral";
  const upper = String(status ?? "").toUpperCase();
  if (["ACTIVE", "ENABLED", "OK", "CONFIRMED", "OPEN", "LIVE"].includes(upper)) return "ok";
  if (["DISABLED", "LOCKED", "REVOKED", "SUSPENDED", "CLOSED"].includes(upper)) return "danger";
  if (["PENDING", "PAUSED", "INVITED", "PROVISIONING", "CUTOVER"].includes(upper)) return "warn";
  return "neutral";
}

export function OperatorErrorState({
  copy,
  code,
  onRetry,
}: {
  copy: OperatorDict;
  code: string | null;
  onRetry?: () => void;
}) {
  const isMfa = code === "operator_mfa_required";
  const isForbidden = code === "operator_forbidden";
  const message = copy.errors[code ?? "unknown"] ?? copy.errors.unknown;
  return (
    <section className="mx-auto max-w-3xl rounded-md border border-hairline bg-surface p-6" role={isMfa || isForbidden ? undefined : "alert"}>
      <div className="flex items-start gap-3">
        <span className={`inline-flex h-9 w-9 shrink-0 items-center justify-center rounded-sm ${isMfa || isForbidden ? "bg-warn-wash text-warn" : "bg-danger-wash text-danger"}`}>
          {isMfa || isForbidden ? <Lock className="h-4 w-4" strokeWidth={1.75} aria-hidden="true" /> : <AlertCircle className="h-4 w-4" strokeWidth={1.75} aria-hidden="true" />}
        </span>
        <div>
          <h1 className="font-display text-2xl font-medium tracking-[-0.02em] text-ink">
            {isMfa ? copy.common.mfaRequiredTitle : isForbidden ? copy.common.forbiddenTitle : copy.common.unavailableTitle}
          </h1>
          <p className="mt-2 max-w-2xl text-sm leading-relaxed text-pebble">
            {isMfa ? copy.common.mfaRequiredBody : isForbidden ? copy.common.forbiddenBody : message}
          </p>
          {isMfa ? (
            <Link href="/profile" className="mt-4 inline-flex min-h-10 items-center rounded-sm bg-ink px-4 text-sm font-semibold text-canvas hover:bg-inkline">
              {copy.shell.profile}
            </Link>
          ) : onRetry && !isForbidden ? (
            <button type="button" onClick={onRetry} className="mt-4 inline-flex min-h-10 items-center rounded-sm bg-ink px-4 text-sm font-semibold text-canvas hover:bg-inkline">
              {copy.common.retry}
            </button>
          ) : null}
        </div>
      </div>
    </section>
  );
}

export function Pagination({
  copy,
  page,
  pageSize,
  total,
  onPage,
}: {
  copy: OperatorDict;
  page: number;
  pageSize: number;
  total: number;
  onPage: (page: number) => void;
}) {
  const pages = Math.max(1, Math.ceil(total / pageSize));
  return (
    <div className="flex flex-wrap items-center justify-between gap-3 border-t border-hairline px-4 py-3 text-sm text-pebble">
      <span className="tabular-nums">
        {copy.common.page} {page} / {pages} · {total} {copy.common.rows}
      </span>
      <div className="flex gap-2">
        <button type="button" disabled={page <= 1} onClick={() => onPage(page - 1)} className="min-h-9 rounded-sm border border-control px-3 font-medium text-ink disabled:cursor-not-allowed disabled:opacity-50">
          {copy.common.previous}
        </button>
        <button type="button" disabled={page >= pages} onClick={() => onPage(page + 1)} className="min-h-9 rounded-sm border border-control px-3 font-medium text-ink disabled:cursor-not-allowed disabled:opacity-50">
          {copy.common.next}
        </button>
      </div>
    </div>
  );
}

export function statusLabel(copy: OperatorDict, status: string | null | undefined): string {
  const upper = String(status ?? "").toUpperCase();
  return copy.common.statusLabels[upper] ?? String(status ?? copy.common.notAvailable);
}

export function Badge({ value, label }: { value: string | boolean | null | undefined; label: React.ReactNode }) {
  return <StatusBadge tone={statusTone(value)} label={label} />;
}
