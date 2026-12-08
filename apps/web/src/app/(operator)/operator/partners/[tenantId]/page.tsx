"use client";

import React, { useCallback, useEffect, useState } from "react";
import Link from "next/link";
import { useParams } from "next/navigation";
import { ArrowLeft } from "lucide-react";
import {
  ApiProblemError,
  fetchOperatorOperators,
  fetchOperatorPartner,
  type OperatorRosterResponse,
  type OperatorPartnerDetailResponse,
} from "@/lib/api/client";
import { OPERATOR_MESSAGES } from "@/lib/i18n/operatorMessages";
import { useLocale } from "@/lib/i18n/LocaleProvider";
import { Badge, OperatorErrorState, asNumber, formatDate, formatDateTime, statusLabel } from "@/components/operator/operatorUi";
import { LifecycleControls } from "./LifecycleControls";
import { useOperatorRole } from "@/components/operator/useOperatorRole";
import { ProfileSection } from "./ProfileSection";
import { AddAdminControl } from "./AddAdminControl";
import { SubscriptionSection } from "./SubscriptionSection";
import { roleTemplateLabel } from "@/lib/i18n/accessLabels";


function localizedRoleSummary(summary: string, locale: string): string {
  return locale === "id-ID" ? summary.replace(/(\d+) permissions\)/, "$1 izin)") : summary;
}

export default function OperatorPartnerDetailPage() {
  const operatorRole = useOperatorRole();
  const mayManagePartners = operatorRole === "SALES" || operatorRole === "SUPER_ADMIN";
  const mayRecoverAdmin = operatorRole === "SUPPORT" || operatorRole === "SUPER_ADMIN";
  const params = useParams<{ tenantId: string }>();
  const tenantId = params.tenantId;
  const { locale } = useLocale();
  const copy = OPERATOR_MESSAGES[locale];
  const [data, setData] = useState<OperatorPartnerDetailResponse | null>(null);
  const [errorCode, setErrorCode] = useState<string | null>(null);
  const [loading, setLoading] = useState(true);

  const load = useCallback(async () => {
    setLoading(true);
    setErrorCode(null);
    try {
      setData(await fetchOperatorPartner(tenantId));
    } catch (err) {
      setErrorCode((err as ApiProblemError).errorCode ?? "unknown");
    } finally {
      setLoading(false);
    }
  }, [tenantId]);

  useEffect(() => {
    // eslint-disable-next-line react-hooks/set-state-in-effect -- initial operator directory fetch starts after mount
    void load();
  }, [load]);

  const [operators, setOperators] = useState<OperatorRosterResponse | null>(null);
  useEffect(() => {
    fetchOperatorOperators().then(setOperators).catch(() => {});
  }, []);

  if (errorCode && !data) return <OperatorErrorState copy={copy} code={errorCode} onRetry={() => void load()} />;
  if (loading && !data) return <p className="text-sm text-pebble">{copy.common.loading}</p>;
  if (!data) return null;

  return (
    <div className="space-y-5">
      <div>
        <Link href="/operator" className="inline-flex items-center gap-1.5 text-sm font-medium text-pebble hover:text-ink">
          <ArrowLeft className="h-4 w-4" strokeWidth={1.75} aria-hidden="true" />
          {copy.common.back}
        </Link>
        <div className="mt-3 flex flex-wrap items-start justify-between gap-3 border-b border-hairline pb-4">
          <div>
            <h1 className="font-display text-2xl font-medium tracking-[-0.02em] text-ink">
              {data.code} — {data.name}
            </h1>
            <p className="mt-1 max-w-3xl text-sm leading-relaxed text-pebble">{copy.partners.detailLead}</p>
          </div>
          <div className="flex items-center gap-2">
            <Badge value={data.status} label={statusLabel(copy, data.status)} />
            {mayManagePartners ? <LifecycleControls copy={copy} tenantId={tenantId} status={data.status} onDone={() => void load()} /> : null}
          </div>
        </div>
      </div>

      <section className="grid gap-3 sm:grid-cols-2 lg:grid-cols-4" aria-label={copy.partners.detailHeading}>
        {[
          [copy.partners.entities, asNumber(data.entityCount)],
          [copy.partners.seats, asNumber(data.seatsUsed)],
          [copy.partners.lastSignIn, formatDateTime(data.lastSignInAtUtc, locale, copy.common.never)],
          [copy.partners.created, formatDate(data.createdAtUtc, locale, copy.common.notAvailable)],
        ].map(([label, value]) => (
          <div key={String(label)} className="rounded-md border border-hairline bg-surface p-4">
            <p className="text-xs font-medium uppercase tracking-[0.08em] text-pebble">{label}</p>
            <p className="mt-2 text-lg font-semibold tabular-nums text-ink">{value}</p>
          </div>
        ))}
      </section>

      {mayManagePartners ? <ProfileSection copy={copy} tenantId={tenantId} profile={data.profile ?? null} operators={operators} onSaved={() => void load()} /> : null}

      {mayManagePartners ? <SubscriptionSection copy={copy} locale={locale} tenantId={tenantId} detail={data} onSaved={() => void load()} /> : null}

      <section className="overflow-hidden rounded-md border border-hairline bg-surface">
        <div className="border-b border-hairline px-4 py-3">
          <h2 className="text-base font-semibold text-ink">{copy.partners.entitiesHeading}</h2>
        </div>
        <div className="overflow-x-auto">
          <table className="w-full min-w-[720px] text-left text-sm">
            <thead className="border-b border-hairline bg-hover text-xs uppercase tracking-[0.08em] text-pebble">
              <tr>
                <th scope="col" className="px-4 py-3 font-medium">{copy.partners.entity}</th>
                <th scope="col" className="px-4 py-3 font-medium">{copy.common.status}</th>
                <th scope="col" className="px-4 py-3 font-medium">{copy.partners.operationalStatus}</th>
                <th scope="col" className="px-4 py-3 font-medium">{copy.partners.created}</th>
                <th scope="col" className="relative px-4 py-3 font-medium"><span className="sr-only">{copy.addAdmin.action}</span></th>
              </tr>
            </thead>
            <tbody className="divide-y divide-hairline">
              {data.entities.map((entity) => (
                <tr key={entity.entityId}>
                  <td className="px-4 py-3"><span className="font-code text-[13px] font-semibold text-ink">{entity.code}</span><span className="block text-pebble">{entity.name}</span></td>
                  <td className="px-4 py-3"><Badge value={entity.status} label={statusLabel(copy, entity.status)} /></td>
                  <td className="px-4 py-3"><Badge value={entity.operationalStatus} label={statusLabel(copy, entity.operationalStatus)} /></td>
                  <td className="px-4 py-3 text-pebble">{formatDate(entity.createdAtUtc, locale, copy.common.notAvailable)}</td>
                  <td className="px-4 py-3 text-right">
                    {entity.hasActiveAdmin || !mayRecoverAdmin ? null : (
                      <AddAdminControl copy={copy} tenantId={tenantId} entityId={entity.entityId} onDone={() => void load()} />
                    )}
                  </td>
                </tr>
              ))}
            </tbody>
          </table>
        </div>
        {data.entities.length === 0 ? <p className="px-4 py-8 text-center text-sm text-pebble">{copy.partners.emptyEntities}</p> : null}
      </section>

      <section className="overflow-hidden rounded-md border border-hairline bg-surface">
        <div className="border-b border-hairline px-4 py-3">
          <h2 className="text-base font-semibold text-ink">{copy.partners.membersHeading}</h2>
        </div>
        <div className="overflow-x-auto">
          <table className="w-full min-w-[900px] text-left text-sm">
            <thead className="border-b border-hairline bg-hover text-xs uppercase tracking-[0.08em] text-pebble">
              <tr>
                <th scope="col" className="px-4 py-3 font-medium">{copy.partners.member}</th>
                <th scope="col" className="px-4 py-3 font-medium">{copy.partners.account}</th>
                <th scope="col" className="px-4 py-3 font-medium">{copy.partners.membership}</th>
                <th scope="col" className="px-4 py-3 font-medium">{copy.partners.roles}</th>
                <th scope="col" className="px-4 py-3 font-medium">{copy.partners.mfa}</th>
                <th scope="col" className="px-4 py-3 font-medium">{copy.partners.lastSignIn}</th>
              </tr>
            </thead>
            <tbody className="divide-y divide-hairline">
              {data.members.map((member) => (
                <tr key={member.userId}>
                  <td className="px-4 py-3">
                    <Link href={`/operator/users/${member.userId}`} className="font-medium text-ink underline-offset-2 hover:underline">{member.displayName}</Link>
                    <span className="block text-xs text-pebble">{member.email}</span>
                  </td>
                  <td className="px-4 py-3"><Badge value={member.accountActive ? "ACTIVE" : "DISABLED"} label={member.accountActive ? copy.common.active : copy.common.inactive} /></td>
                  <td className="px-4 py-3"><Badge value={member.membershipStatus} label={statusLabel(copy, member.membershipStatus)} /></td>
                  <td className="px-4 py-3 text-pebble">{member.roleSummaries.length ? member.roleSummaries.map((summary) => localizedRoleSummary(summary, locale)).join(", ") : copy.common.notAvailable}</td>
                  <td className="px-4 py-3"><Badge value={member.mfaEnabled} label={member.mfaEnabled ? copy.common.enabled : copy.common.disabled} /></td>
                  <td className="px-4 py-3 text-pebble">{formatDateTime(member.lastSignInAtUtc, locale, copy.common.never)}</td>
                </tr>
              ))}
            </tbody>
          </table>
        </div>
        {data.members.length === 0 ? <p className="px-4 py-8 text-center text-sm text-pebble">{copy.partners.emptyMembers}</p> : null}
      </section>

      <section className="overflow-hidden rounded-md border border-hairline bg-surface">
        <div className="border-b border-hairline px-4 py-3">
          <h2 className="text-base font-semibold text-ink">{copy.partners.invitationsHeading}</h2>
        </div>
        <div className="overflow-x-auto">
          <table className="w-full min-w-[680px] text-left text-sm">
            <thead className="border-b border-hairline bg-hover text-xs uppercase tracking-[0.08em] text-pebble">
              <tr>
                <th scope="col" className="px-4 py-3 font-medium">{copy.partners.email}</th>
                <th scope="col" className="px-4 py-3 font-medium">{copy.partners.entity}</th>
                <th scope="col" className="px-4 py-3 font-medium">{copy.partners.roleTemplate}</th>
                <th scope="col" className="px-4 py-3 font-medium">{copy.partners.expires}</th>
              </tr>
            </thead>
            <tbody className="divide-y divide-hairline">
              {data.pendingInvitations.map((invitation) => (
                <tr key={`${invitation.email}-${invitation.entityCode}-${invitation.expiresAtUtc}`}>
                  <td className="px-4 py-3 text-ink">{invitation.email}</td>
                  <td className="px-4 py-3 font-code text-[13px] text-ink">{invitation.entityCode}</td>
                  <td className="px-4 py-3 text-pebble">{roleTemplateLabel(invitation.roleTemplate, locale)}</td>
                  <td className="px-4 py-3 text-pebble">{formatDateTime(invitation.expiresAtUtc, locale, copy.common.notAvailable)}</td>
                </tr>
              ))}
            </tbody>
          </table>
        </div>
        {data.pendingInvitations.length === 0 ? <p className="px-4 py-8 text-center text-sm text-pebble">{copy.partners.emptyInvitations}</p> : null}
      </section>
    </div>
  );
}
