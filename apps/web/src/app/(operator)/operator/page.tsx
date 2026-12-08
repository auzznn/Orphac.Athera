"use client";

import React, { useCallback, useEffect, useState } from "react";
import Link from "next/link";
import { Search } from "lucide-react";
import { ApiProblemError, fetchOperatorPartners, type OperatorPartnerListResponse } from "@/lib/api/client";
import { OPERATOR_MESSAGES } from "@/lib/i18n/operatorMessages";
import { useLocale } from "@/lib/i18n/LocaleProvider";
import { Badge, OperatorErrorState, Pagination, asNumber, formatDate, formatDateTime, statusLabel } from "@/components/operator/operatorUi";

export default function OperatorPartnersPage() {
  const { locale } = useLocale();
  const copy = OPERATOR_MESSAGES[locale];
  const [data, setData] = useState<OperatorPartnerListResponse | null>(null);
  const [errorCode, setErrorCode] = useState<string | null>(null);
  const [loading, setLoading] = useState(true);
  const [searchInput, setSearchInput] = useState("");
  const [search, setSearch] = useState("");
  const [status, setStatus] = useState("");
  const [subscription, setSubscription] = useState("");
  const [page, setPage] = useState(1);
  const pageSize = 25;

  const load = useCallback(async () => {
    setLoading(true);
    setErrorCode(null);
    try {
      setData(await fetchOperatorPartners({ search, status, subscription, page, pageSize }));
    } catch (err) {
      setErrorCode((err as ApiProblemError).errorCode ?? "unknown");
    } finally {
      setLoading(false);
    }
  }, [search, status, subscription, page]);

  useEffect(() => {
    // eslint-disable-next-line react-hooks/set-state-in-effect -- initial operator directory fetch starts after mount
    void load();
  }, [load]);

  if (errorCode && !data) return <OperatorErrorState copy={copy} code={errorCode} onRetry={() => void load()} />;

  const partners = data?.partners ?? [];
  return (
    <div className="space-y-5">
      <div className="flex flex-wrap items-start justify-between gap-3 border-b border-hairline pb-4">
        <div>
          <h1 className="font-display text-2xl font-medium tracking-[-0.02em] text-ink">{copy.partners.heading}</h1>
          <p className="mt-1 max-w-3xl text-sm leading-relaxed text-pebble">{copy.partners.lead}</p>
        </div>
        <Link href="/operator/partners/new" className="inline-flex min-h-11 items-center rounded-sm bg-ink px-4 text-sm font-semibold text-canvas hover:bg-inkline">
          {copy.onboarding.newPartner}
        </Link>
      </div>

      <form
        className="grid gap-3 rounded-md border border-hairline bg-surface p-3 sm:grid-cols-[minmax(0,1fr)_160px_170px_auto_auto] sm:items-end"
        onSubmit={(event) => {
          event.preventDefault();
          setPage(1);
          setSearch(searchInput.trim());
        }}
      >
        <div>
          <label htmlFor="partner-search" className="text-sm font-medium text-ink">{copy.common.search}</label>
          <div className="relative mt-1">
            <Search className="pointer-events-none absolute left-3 top-1/2 h-4 w-4 -translate-y-1/2 text-faint" aria-hidden="true" />
            <input
              id="partner-search"
              value={searchInput}
              onChange={(event) => setSearchInput(event.target.value)}
              placeholder={copy.common.searchPartners}
              className="h-10 w-full rounded-sm border border-control bg-surface pl-9 pr-3 text-sm text-ink placeholder:text-faint"
            />
          </div>
        </div>
        <div>
          <label htmlFor="partner-status" className="text-sm font-medium text-ink">{copy.common.status}</label>
          <select
            id="partner-status"
            value={status}
            onChange={(event) => {
              setStatus(event.target.value);
              setPage(1);
            }}
            className="mt-1 h-10 w-full rounded-sm border border-control bg-surface px-3 text-sm text-ink"
          >
            <option value="">{copy.common.allStatuses}</option>
            <option value="ACTIVE">{copy.common.active}</option>
            <option value="SUSPENDED">{copy.common.statusLabels.SUSPENDED}</option>
            <option value="ARCHIVED">{copy.common.statusLabels.ARCHIVED}</option>
          </select>
        </div>
        <div>
          <label htmlFor="partner-subscription" className="text-sm font-medium text-ink">{copy.subscription.filterLabel}</label>
          <select
            id="partner-subscription"
            value={subscription}
            onChange={(event) => {
              setSubscription(event.target.value);
              setPage(1);
            }}
            className="mt-1 h-10 w-full rounded-sm border border-control bg-surface px-3 text-sm text-ink"
          >
            <option value="">{copy.subscription.filterAll}</option>
            <option value="none">{copy.subscription.filterNone}</option>
            <option value="trial">{copy.subscription.filterTrial}</option>
            <option value="active">{copy.subscription.filterActive}</option>
            <option value="overdue">{copy.subscription.filterOverdue}</option>
            <option value="cancelled">{copy.subscription.filterCancelled}</option>
          </select>
        </div>
        <button type="submit" className="h-10 rounded-sm bg-ink px-4 text-sm font-semibold text-canvas hover:bg-inkline">
          {copy.common.apply}
        </button>
        <button
          type="button"
          onClick={() => {
            setSearchInput("");
            setSearch("");
            setStatus("");
            setSubscription("");
            setPage(1);
          }}
          className="h-10 rounded-sm border border-control px-4 text-sm font-medium text-ink hover:bg-hover"
        >
          {copy.common.clear}
        </button>
      </form>

      <section className="overflow-hidden rounded-md border border-hairline bg-surface">
        <div className="overflow-x-auto">
          <table className="w-full min-w-[840px] border-collapse text-left text-sm">
            <thead className="border-b border-hairline bg-hover text-xs uppercase tracking-[0.08em] text-pebble">
              <tr>
                <th scope="col" className="px-4 py-3 font-medium">{copy.partners.code}</th>
                <th scope="col" className="px-4 py-3 font-medium">{copy.partners.name}</th>
                <th scope="col" className="px-4 py-3 font-medium">{copy.common.status}</th>
                <th scope="col" className="px-4 py-3 text-right font-medium">{copy.partners.entities}</th>
                <th scope="col" className="px-4 py-3 text-right font-medium">{copy.partners.seats}</th>
                <th scope="col" className="px-4 py-3 font-medium">{copy.subscription.plan}</th>
                <th scope="col" className="px-4 py-3 font-medium">{copy.subscription.paidThrough}</th>
                <th scope="col" className="px-4 py-3 font-medium">{copy.partners.lastSignIn}</th>
                <th scope="col" className="px-4 py-3 font-medium">{copy.partners.created}</th>
                <th scope="col" className="relative px-4 py-3 font-medium"><span className="sr-only">{copy.common.view}</span></th>
              </tr>
            </thead>
            <tbody className="divide-y divide-hairline">
              {partners.map((partner) => (
                <tr key={partner.tenantId} className="hover:bg-hover/60">
                  <td className="px-4 py-3 font-code text-[13px] font-semibold text-ink">{partner.code}</td>
                  <td className="px-4 py-3 text-ink">{partner.name}</td>
                  <td className="px-4 py-3"><Badge value={partner.status} label={statusLabel(copy, partner.status)} /></td>
                  <td className="px-4 py-3 text-right tabular-nums text-ink">{asNumber(partner.entityCount)}</td>
                  <td className="px-4 py-3 text-right tabular-nums text-ink">{asNumber(partner.seatsUsed)}</td>
                  <td className="px-4 py-3 text-ink">
                    {partner.subscription ? partner.subscription.planName : copy.common.notAvailable}
                    {partner.subscription?.overdue ? (
                      <span className="ml-2 inline-flex items-center gap-1 rounded-sm border border-danger px-1.5 py-0.5 text-xs font-semibold text-danger">
                        <span aria-hidden="true">●</span> {copy.subscription.overdueBadge}
                      </span>
                    ) : null}
                  </td>
                  <td className="px-4 py-3 text-pebble">{partner.subscription ? formatDate(partner.subscription.paidThrough ?? null, locale, copy.common.notAvailable) : copy.common.notAvailable}</td>
                  <td className="px-4 py-3 text-pebble">{formatDateTime(partner.lastSignInAtUtc, locale, copy.common.never)}</td>
                  <td className="px-4 py-3 text-pebble">{formatDate(partner.createdAtUtc, locale, copy.common.notAvailable)}</td>
                  <td className="px-4 py-3 text-right">
                    <Link href={`/operator/partners/${partner.tenantId}`} className="font-medium text-ink underline-offset-2 hover:underline">
                      {copy.common.view}
                    </Link>
                  </td>
                </tr>
              ))}
            </tbody>
          </table>
        </div>
        {!loading && partners.length === 0 ? <p className="px-4 py-10 text-center text-sm text-pebble">{copy.common.empty}</p> : null}
        {loading ? <p className="px-4 py-10 text-center text-sm text-pebble">{copy.common.loading}</p> : null}
        {data ? <Pagination copy={copy} page={asNumber(data.page)} pageSize={asNumber(data.pageSize)} total={asNumber(data.totalCount)} onPage={setPage} /> : null}
      </section>
    </div>
  );
}
