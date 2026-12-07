"use client";

import React, { useCallback, useEffect, useState } from "react";
import { ApiProblemError, fetchOperatorActivity, type OperatorActivityResponse } from "@/lib/api/client";
import { OPERATOR_MESSAGES } from "@/lib/i18n/operatorMessages";
import { useLocale } from "@/lib/i18n/LocaleProvider";
import { OperatorErrorState, Pagination, asNumber, formatDateTime } from "@/components/operator/operatorUi";

export default function OperatorActivityPage() {
  const { locale } = useLocale();
  const copy = OPERATOR_MESSAGES[locale];
  const [data, setData] = useState<OperatorActivityResponse | null>(null);
  const [errorCode, setErrorCode] = useState<string | null>(null);
  const [loading, setLoading] = useState(true);
  const [page, setPage] = useState(1);
  const pageSize = 25;

  const load = useCallback(async () => {
    setLoading(true);
    setErrorCode(null);
    try {
      setData(await fetchOperatorActivity({ page, pageSize }));
    } catch (err) {
      setErrorCode((err as ApiProblemError).errorCode ?? "unknown");
    } finally {
      setLoading(false);
    }
  }, [page]);

  useEffect(() => {
    // eslint-disable-next-line react-hooks/set-state-in-effect -- initial operator directory fetch starts after mount
    void load();
  }, [load]);

  if (errorCode && !data) return <OperatorErrorState copy={copy} code={errorCode} onRetry={() => void load()} />;
  const events = data?.events ?? [];

  return (
    <div className="space-y-5">
      <div className="border-b border-hairline pb-4">
        <h1 className="font-display text-2xl font-medium tracking-[-0.02em] text-ink">{copy.activity.heading}</h1>
        <p className="mt-1 max-w-3xl text-sm leading-relaxed text-pebble">{copy.activity.lead}</p>
      </div>

      <section className="overflow-hidden rounded-md border border-hairline bg-surface">
        <div className="overflow-x-auto">
          <table className="w-full min-w-[980px] text-left text-sm">
            <thead className="border-b border-hairline bg-hover text-xs uppercase tracking-[0.08em] text-pebble">
              <tr>
                <th scope="col" className="px-4 py-3 font-medium">{copy.activity.time}</th>
                <th scope="col" className="px-4 py-3 font-medium">{copy.activity.event}</th>
                <th scope="col" className="px-4 py-3 font-medium">{copy.activity.operator}</th>
                <th scope="col" className="px-4 py-3 font-medium">{copy.activity.subject}</th>
                <th scope="col" className="px-4 py-3 font-medium">{copy.activity.reason}</th>
                <th scope="col" className="px-4 py-3 font-medium">{copy.users.ipAddress}</th>
              </tr>
            </thead>
            <tbody className="divide-y divide-hairline">
              {events.map((event) => (
                <tr key={event.eventId}>
                  <td className="whitespace-nowrap px-4 py-3 tabular-nums text-pebble">{formatDateTime(event.occurredAtUtc, locale, copy.common.notAvailable)}</td>
                  <td className="px-4 py-3 font-medium text-ink">{copy.activity.events[event.eventType] ?? event.eventType}</td>
                  <td className="px-4 py-3 text-pebble">{event.operatorEmail ?? copy.activity.system}</td>
                  <td className="px-4 py-3 text-pebble"><span className="font-code text-xs">{event.subjectType}</span><span className="block max-w-[240px] truncate text-xs" title={event.subjectId}>{event.subjectId}</span></td>
                  <td className="px-4 py-3 text-pebble">{event.reason ?? copy.common.notAvailable}</td>
                  <td className="px-4 py-3 text-pebble">{event.ipAddress ?? copy.common.notAvailable}</td>
                </tr>
              ))}
            </tbody>
          </table>
        </div>
        {!loading && events.length === 0 ? <p className="px-4 py-10 text-center text-sm text-pebble">{copy.activity.empty}</p> : null}
        {loading ? <p className="px-4 py-10 text-center text-sm text-pebble">{copy.common.loading}</p> : null}
        {data ? <Pagination copy={copy} page={asNumber(data.page)} pageSize={asNumber(data.pageSize)} total={asNumber(data.totalCount)} onPage={setPage} /> : null}
      </section>
    </div>
  );
}
