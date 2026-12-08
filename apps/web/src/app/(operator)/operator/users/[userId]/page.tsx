"use client";

import React, { useCallback, useEffect, useState } from "react";
import Link from "next/link";
import { useParams } from "next/navigation";
import { ArrowLeft } from "lucide-react";
import { ApiProblemError, fetchOperatorUser, type OperatorUserDetailResponse } from "@/lib/api/client";
import { OPERATOR_MESSAGES } from "@/lib/i18n/operatorMessages";
import { useLocale } from "@/lib/i18n/LocaleProvider";
import { Badge, OperatorErrorState, asNumber, formatDateTime, statusLabel } from "@/components/operator/operatorUi";
import { UserActions } from "./UserActions";

export default function OperatorUserDetailPage() {
  const params = useParams<{ userId: string }>();
  const userId = params.userId;
  const { locale } = useLocale();
  const copy = OPERATOR_MESSAGES[locale];
  const [data, setData] = useState<OperatorUserDetailResponse | null>(null);
  const [errorCode, setErrorCode] = useState<string | null>(null);
  const [loading, setLoading] = useState(true);

  const load = useCallback(async () => {
    setLoading(true);
    setErrorCode(null);
    try {
      setData(await fetchOperatorUser(userId));
    } catch (err) {
      setErrorCode((err as ApiProblemError).errorCode ?? "unknown");
    } finally {
      setLoading(false);
    }
  }, [userId]);

  useEffect(() => {
    // eslint-disable-next-line react-hooks/set-state-in-effect -- initial operator directory fetch starts after mount
    void load();
  }, [load]);

  if (errorCode && !data) return <OperatorErrorState copy={copy} code={errorCode} onRetry={() => void load()} />;
  if (loading && !data) return <p className="text-sm text-pebble">{copy.common.loading}</p>;
  if (!data) return null;

  return (
    <div className="space-y-5">
      <div>
        <Link href="/operator/users" className="inline-flex items-center gap-1.5 text-sm font-medium text-pebble hover:text-ink">
          <ArrowLeft className="h-4 w-4" strokeWidth={1.75} aria-hidden="true" />
          {copy.common.back}
        </Link>
        <div className="mt-3 flex flex-wrap items-start justify-between gap-3 border-b border-hairline pb-4">
          <div>
            <h1 className="font-display text-2xl font-medium tracking-[-0.02em] text-ink">{data.displayName}</h1>
            <p className="mt-1 text-sm text-pebble">{data.email}</p>
            <p className="mt-2 max-w-3xl text-sm leading-relaxed text-pebble">{copy.users.detailLead}</p>
          </div>
          <div className="flex flex-wrap gap-2">
            <Badge value={data.isActive ? "ACTIVE" : "DISABLED"} label={data.isActive ? copy.common.active : copy.common.inactive} />
            <Badge value={data.mfaEnabled} label={`${copy.partners.mfa}: ${data.mfaEnabled ? copy.common.enabled : copy.common.disabled}`} />
            {data.lockedOut ? <Badge value="LOCKED" label={copy.users.lockedOut} /> : null}
          </div>
        </div>
      </div>

      <section className="grid gap-3 sm:grid-cols-3" aria-label={copy.users.detailHeading}>
        {[
          [copy.users.workspaces, asNumber(data.workspaceCount)],
          [copy.users.operator, data.isOperator ? copy.common.yes : copy.common.no],
          [copy.partners.lastSignIn, formatDateTime(data.lastSignInAtUtc, locale, copy.common.never)],
        ].map(([label, value]) => (
          <div key={String(label)} className="rounded-md border border-hairline bg-surface p-4">
            <p className="text-xs font-medium uppercase tracking-[0.08em] text-pebble">{label}</p>
            <p className="mt-2 text-lg font-semibold tabular-nums text-ink">{value}</p>
          </div>
        ))}
      </section>

      <UserActions
        copy={copy}
        userId={userId}
        isActive={data.isActive}
        isOperator={data.isOperator}
        onDone={() => void load()}
      />

      <section className="overflow-hidden rounded-md border border-hairline bg-surface">
        <div className="border-b border-hairline px-4 py-3">
          <h2 className="text-base font-semibold text-ink">{copy.users.membershipsHeading}</h2>
        </div>
        <div className="overflow-x-auto">
          <table className="w-full min-w-[560px] text-left text-sm">
            <thead className="border-b border-hairline bg-hover text-xs uppercase tracking-[0.08em] text-pebble">
              <tr>
                <th scope="col" className="px-4 py-3 font-medium">{copy.users.tenant}</th>
                <th scope="col" className="px-4 py-3 font-medium">{copy.common.status}</th>
              </tr>
            </thead>
            <tbody className="divide-y divide-hairline">
              {data.memberships.map((membership) => (
                <tr key={`${membership.tenantCode}-${membership.status}`}>
                  <td className="px-4 py-3"><span className="font-code text-[13px] font-semibold text-ink">{membership.tenantCode}</span><span className="block text-pebble">{membership.tenantName}</span></td>
                  <td className="px-4 py-3"><Badge value={membership.status} label={statusLabel(copy, membership.status)} /></td>
                </tr>
              ))}
            </tbody>
          </table>
        </div>
        {data.memberships.length === 0 ? <p className="px-4 py-8 text-center text-sm text-pebble">{copy.users.emptyMemberships}</p> : null}
      </section>

      <section className="overflow-hidden rounded-md border border-hairline bg-surface">
        <div className="border-b border-hairline px-4 py-3">
          <h2 className="text-base font-semibold text-ink">{copy.users.sessionsHeading}</h2>
        </div>
        <div className="overflow-x-auto">
          <table className="w-full min-w-[860px] text-left text-sm">
            <thead className="border-b border-hairline bg-hover text-xs uppercase tracking-[0.08em] text-pebble">
              <tr>
                <th scope="col" className="px-4 py-3 font-medium">{copy.users.session}</th>
                <th scope="col" className="px-4 py-3 font-medium">{copy.users.started}</th>
                <th scope="col" className="px-4 py-3 font-medium">{copy.users.lastSeen}</th>
                <th scope="col" className="px-4 py-3 font-medium">{copy.users.ipAddress}</th>
                <th scope="col" className="px-4 py-3 font-medium">{copy.users.device}</th>
              </tr>
            </thead>
            <tbody className="divide-y divide-hairline">
              {data.liveSessions.map((session) => (
                <tr key={session.sessionId}>
                  <td className="px-4 py-3 font-code text-xs text-pebble">{session.sessionId}</td>
                  <td className="px-4 py-3 text-pebble">{formatDateTime(session.createdAtUtc, locale, copy.common.notAvailable)}</td>
                  <td className="px-4 py-3 text-pebble">{formatDateTime(session.lastSeenAtUtc, locale, copy.common.notAvailable)}</td>
                  <td className="px-4 py-3 text-pebble">{session.ipAddress ?? copy.common.notAvailable}</td>
                  <td className="max-w-[320px] truncate px-4 py-3 text-pebble" title={session.userAgent ?? undefined}>{session.userAgent ?? copy.common.notAvailable}</td>
                </tr>
              ))}
            </tbody>
          </table>
        </div>
        {data.liveSessions.length === 0 ? <p className="px-4 py-8 text-center text-sm text-pebble">{copy.users.emptySessions}</p> : null}
      </section>
    </div>
  );
}
