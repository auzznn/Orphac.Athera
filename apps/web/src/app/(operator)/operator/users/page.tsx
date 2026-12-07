"use client";

import React, { useCallback, useEffect, useState } from "react";
import Link from "next/link";
import { Search } from "lucide-react";
import { ApiProblemError, fetchOperatorUsers, type OperatorUserListResponse } from "@/lib/api/client";
import { OPERATOR_MESSAGES } from "@/lib/i18n/operatorMessages";
import { useLocale } from "@/lib/i18n/LocaleProvider";
import { Badge, OperatorErrorState, Pagination, asNumber, formatDateTime } from "@/components/operator/operatorUi";

export default function OperatorUsersPage() {
  const { locale } = useLocale();
  const copy = OPERATOR_MESSAGES[locale];
  const [data, setData] = useState<OperatorUserListResponse | null>(null);
  const [errorCode, setErrorCode] = useState<string | null>(null);
  const [loading, setLoading] = useState(true);
  const [searchInput, setSearchInput] = useState("");
  const [search, setSearch] = useState("");
  const [page, setPage] = useState(1);
  const pageSize = 25;

  const load = useCallback(async () => {
    setLoading(true);
    setErrorCode(null);
    try {
      setData(await fetchOperatorUsers({ search, page, pageSize }));
    } catch (err) {
      setErrorCode((err as ApiProblemError).errorCode ?? "unknown");
    } finally {
      setLoading(false);
    }
  }, [search, page]);

  useEffect(() => {
    // eslint-disable-next-line react-hooks/set-state-in-effect -- initial operator directory fetch starts after mount
    void load();
  }, [load]);

  if (errorCode && !data) return <OperatorErrorState copy={copy} code={errorCode} onRetry={() => void load()} />;
  const users = data?.users ?? [];

  return (
    <div className="space-y-5">
      <div className="border-b border-hairline pb-4">
        <h1 className="font-display text-2xl font-medium tracking-[-0.02em] text-ink">{copy.users.heading}</h1>
        <p className="mt-1 max-w-3xl text-sm leading-relaxed text-pebble">{copy.users.lead}</p>
      </div>

      <form
        className="flex flex-col gap-3 rounded-md border border-hairline bg-surface p-3 sm:flex-row sm:items-end"
        onSubmit={(event) => {
          event.preventDefault();
          setPage(1);
          setSearch(searchInput.trim());
        }}
      >
        <div className="min-w-0 flex-1">
          <label htmlFor="user-search" className="text-sm font-medium text-ink">{copy.common.search}</label>
          <div className="relative mt-1">
            <Search className="pointer-events-none absolute left-3 top-1/2 h-4 w-4 -translate-y-1/2 text-faint" aria-hidden="true" />
            <input
              id="user-search"
              value={searchInput}
              onChange={(event) => setSearchInput(event.target.value)}
              placeholder={copy.common.searchUsers}
              className="h-10 w-full rounded-sm border border-control bg-surface pl-9 pr-3 text-sm text-ink placeholder:text-faint"
            />
          </div>
        </div>
        <button type="submit" className="h-10 rounded-sm bg-ink px-4 text-sm font-semibold text-canvas hover:bg-inkline">
          {copy.common.apply}
        </button>
        <button
          type="button"
          onClick={() => {
            setSearchInput("");
            setSearch("");
            setPage(1);
          }}
          className="h-10 rounded-sm border border-control px-4 text-sm font-medium text-ink hover:bg-hover"
        >
          {copy.common.clear}
        </button>
      </form>

      <section className="overflow-hidden rounded-md border border-hairline bg-surface">
        <div className="overflow-x-auto">
          <table className="w-full min-w-[860px] text-left text-sm">
            <thead className="border-b border-hairline bg-hover text-xs uppercase tracking-[0.08em] text-pebble">
              <tr>
                <th scope="col" className="px-4 py-3 font-medium">{copy.users.user}</th>
                <th scope="col" className="px-4 py-3 font-medium">{copy.users.email}</th>
                <th scope="col" className="px-4 py-3 font-medium">{copy.partners.account}</th>
                <th scope="col" className="px-4 py-3 font-medium">{copy.partners.mfa}</th>
                <th scope="col" className="px-4 py-3 text-right font-medium">{copy.users.workspaces}</th>
                <th scope="col" className="px-4 py-3 font-medium">{copy.users.operator}</th>
                <th scope="col" className="px-4 py-3 font-medium">{copy.partners.lastSignIn}</th>
                <th scope="col" className="relative px-4 py-3 font-medium"><span className="sr-only">{copy.common.view}</span></th>
              </tr>
            </thead>
            <tbody className="divide-y divide-hairline">
              {users.map((user) => (
                <tr key={user.userId} className="hover:bg-hover/60">
                  <td className="px-4 py-3 font-medium text-ink">{user.displayName}</td>
                  <td className="px-4 py-3 text-pebble">{user.email}</td>
                  <td className="px-4 py-3"><Badge value={user.isActive ? "ACTIVE" : "DISABLED"} label={user.isActive ? copy.common.active : copy.common.inactive} /></td>
                  <td className="px-4 py-3"><Badge value={user.mfaEnabled} label={user.mfaEnabled ? copy.common.enabled : copy.common.disabled} /></td>
                  <td className="px-4 py-3 text-right tabular-nums text-ink">{asNumber(user.workspaceCount)}</td>
                  <td className="px-4 py-3"><Badge value={user.isOperator} label={user.isOperator ? copy.common.yes : copy.common.no} /></td>
                  <td className="px-4 py-3 text-pebble">{formatDateTime(user.lastSignInAtUtc, locale, copy.common.never)}</td>
                  <td className="px-4 py-3 text-right">
                    <Link href={`/operator/users/${user.userId}`} className="font-medium text-ink underline-offset-2 hover:underline">
                      {copy.common.view}
                    </Link>
                  </td>
                </tr>
              ))}
            </tbody>
          </table>
        </div>
        {!loading && users.length === 0 ? <p className="px-4 py-10 text-center text-sm text-pebble">{copy.common.empty}</p> : null}
        {loading ? <p className="px-4 py-10 text-center text-sm text-pebble">{copy.common.loading}</p> : null}
        {data ? <Pagination copy={copy} page={asNumber(data.page)} pageSize={asNumber(data.pageSize)} total={asNumber(data.totalCount)} onPage={setPage} /> : null}
      </section>
    </div>
  );
}
