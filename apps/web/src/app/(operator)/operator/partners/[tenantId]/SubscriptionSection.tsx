"use client";

import React, { useState } from "react";
import {
  ApiProblemError,
  recordOperatorSubscription,
  type OperatorPartnerDetailResponse,
} from "@/lib/api/client";
import type { OperatorDict } from "@/lib/i18n/operatorMessages";
import { formatIdr } from "@/lib/i18n/messages";
import { formatDate, formatDateTime } from "@/components/operator/operatorUi";

function cycleLabel(copy: OperatorDict, cycle: string): string {
  return cycle === "ANNUAL" ? copy.subscription.cycleAnnual : copy.subscription.cycleMonthly;
}

function statusText(copy: OperatorDict, status: string): string {
  if (status === "TRIAL") return copy.subscription.statusTrial;
  if (status === "CANCELLED") return copy.subscription.statusCancelled;
  return copy.subscription.statusActive;
}

export function SubscriptionSection({
  copy,
  locale,
  tenantId,
  detail,
  onSaved,
}: {
  copy: OperatorDict;
  locale: string;
  tenantId: string;
  detail: OperatorPartnerDetailResponse;
  onSaved: () => void;
}) {
  const sub = copy.subscription;
  const current = detail.subscription ?? null;
  const [planName, setPlanName] = useState(current?.planName ?? "");
  const [status, setStatus] = useState(current?.status ?? "ACTIVE");
  const [billingCycle, setBillingCycle] = useState(current?.billingCycle ?? "MONTHLY");
  const [priceAmount, setPriceAmount] = useState(current != null ? String(current.priceAmount) : "0");
  const [seatLimit, setSeatLimit] = useState(current?.seatLimit != null ? String(current.seatLimit) : "");
  const [startsOn, setStartsOn] = useState(current?.startsOn ?? new Date().toISOString().slice(0, 10));
  const [paidThrough, setPaidThrough] = useState(current?.paidThrough ?? "");
  const [notes, setNotes] = useState("");
  const [reason, setReason] = useState("");
  const [working, setWorking] = useState(false);
  const [errorCode, setErrorCode] = useState<string | null>(null);
  const [notice, setNotice] = useState<string | null>(null);
  const [formOpen, setFormOpen] = useState(false);

  const seatsUsed = Number(detail.seatsUsed ?? 0);
  const limit = detail.seatLimit != null ? Number(detail.seatLimit) : null;
  const over = limit != null && seatsUsed > limit;

  async function submit(event: React.FormEvent) {
    event.preventDefault();
    if (!reason.trim()) {
      setErrorCode("reason_required");
      return;
    }
    setWorking(true);
    setErrorCode(null);
    setNotice(null);
    try {
      await recordOperatorSubscription(tenantId, {
        planName: planName.trim(),
        status,
        billingCycle,
        priceAmount: Number(priceAmount),
        currencyCode: "IDR",
        seatLimit: seatLimit.trim() === "" ? null : Number(seatLimit),
        startsOn,
        paidThrough: paidThrough === "" ? null : paidThrough,
        notes: notes.trim() === "" ? null : notes.trim(),
        expectedCurrentVersion: current?.version ?? 0,
        reason: reason.trim(),
      });
      setNotice(sub.recorded);
      setReason("");
      setFormOpen(false);
      onSaved();
    } catch (err) {
      setErrorCode((err as ApiProblemError).errorCode ?? "unknown");
    } finally {
      setWorking(false);
    }
  }

  const inputClass = "h-10 w-full rounded-sm border border-control bg-surface px-3 text-sm text-ink";
  const labelClass = "text-sm font-medium text-ink";

  return (
    <section className="overflow-hidden rounded-md border border-hairline bg-surface" aria-label={sub.heading}>
      <div className="flex flex-wrap items-center justify-between gap-2 border-b border-hairline px-4 py-3">
        <h2 className="text-base font-semibold text-ink">{sub.heading}</h2>
        <button
          type="button"
          onClick={() => setFormOpen((open) => !open)}
          className="min-h-11 rounded-sm border border-control px-3 text-sm font-medium text-ink hover:bg-hover"
        >
          {sub.recordHeading}
        </button>
      </div>

      <div className="px-4 py-4">
        {notice ? <p className="mb-3 text-sm font-medium text-ink">{notice}</p> : null}
        {current ? (
          <dl className="grid gap-x-6 gap-y-3 sm:grid-cols-2 lg:grid-cols-4">
            {[
              [sub.plan, current.planName],
              [sub.status, statusText(copy, current.status)],
              [sub.billingCycle, cycleLabel(copy, current.billingCycle)],
              [sub.price, formatIdr(current.priceAmount)],
              [sub.seatLimit, current.seatLimit != null ? String(current.seatLimit) : sub.unlimitedSeats],
              [sub.startsOn, formatDate(current.startsOn, locale, copy.common.notAvailable)],
              [sub.paidThrough, formatDate(current.paidThrough ?? null, locale, copy.common.notAvailable)],
            ].map(([label, value]) => (
              <div key={String(label)}>
                <dt className="text-xs font-medium uppercase tracking-[0.08em] text-pebble">{label}</dt>
                <dd className="mt-1 text-sm font-medium text-ink">{value}</dd>
              </div>
            ))}
            <div>
              <dt className="text-xs font-medium uppercase tracking-[0.08em] text-pebble">{sub.seatsUsage}</dt>
              <dd className="mt-1 text-sm font-medium text-ink">
                {limit != null ? `${seatsUsed} / ${limit}` : `${seatsUsed} / ${sub.unlimitedSeats}`}
                {detail.pendingInvitationSeats ? ` (+${detail.pendingInvitationSeats} ${sub.pendingInvites})` : ""}
                {over ? (
                  <span className="ml-2 rounded-sm border border-danger px-1.5 py-0.5 text-xs font-semibold text-danger">
                    {seatsUsed - limit!} {sub.seatsOver}
                  </span>
                ) : null}
              </dd>
            </div>
            {current.overdue ? (
              <div>
                <dt className="text-xs font-medium uppercase tracking-[0.08em] text-pebble">{sub.paidThrough}</dt>
                <dd className="mt-1">
                  <span className="inline-flex items-center gap-1.5 rounded-sm border border-danger px-2 py-0.5 text-xs font-semibold text-danger">
                    <span aria-hidden="true">●</span> {sub.overdueBadge}
                  </span>
                </dd>
              </div>
            ) : null}
          </dl>
        ) : (
          <p className="text-sm text-pebble">{sub.noneRecorded}</p>
        )}
      </div>

      {formOpen ? (
        <form onSubmit={submit} className="border-t border-hairline px-4 py-4">
          <p className="mb-3 text-sm leading-relaxed text-pebble">{sub.recordLead}</p>
          {errorCode ? <p className="mb-3 text-sm font-medium text-danger">{copy.errors[errorCode] ?? copy.errors.unknown}</p> : null}
          <div className="grid gap-3 sm:grid-cols-2 lg:grid-cols-3">
            <div>
              <label htmlFor="sub-plan" className={labelClass}>{sub.plan}</label>
              <input id="sub-plan" required maxLength={80} value={planName} onChange={(e) => setPlanName(e.target.value)} className={`mt-1 ${inputClass}`} />
            </div>
            <div>
              <label htmlFor="sub-status" className={labelClass}>{sub.status}</label>
              <select id="sub-status" value={status} onChange={(e) => setStatus(e.target.value)} className={`mt-1 ${inputClass}`}>
                <option value="TRIAL">{sub.statusTrial}</option>
                <option value="ACTIVE">{sub.statusActive}</option>
                <option value="CANCELLED">{sub.statusCancelled}</option>
              </select>
            </div>
            <div>
              <label htmlFor="sub-cycle" className={labelClass}>{sub.billingCycle}</label>
              <select id="sub-cycle" value={billingCycle} onChange={(e) => setBillingCycle(e.target.value)} className={`mt-1 ${inputClass}`}>
                <option value="MONTHLY">{sub.cycleMonthly}</option>
                <option value="ANNUAL">{sub.cycleAnnual}</option>
              </select>
            </div>
            <div>
              <label htmlFor="sub-price" className={labelClass}>{sub.price}</label>
              <input id="sub-price" required type="number" min="0" step="0.01" inputMode="decimal" value={priceAmount} onChange={(e) => setPriceAmount(e.target.value)} className={`mt-1 ${inputClass}`} />
            </div>
            <div>
              <label htmlFor="sub-seats" className={labelClass}>{sub.seatLimit}</label>
              <input id="sub-seats" type="number" min="1" step="1" inputMode="numeric" value={seatLimit} onChange={(e) => setSeatLimit(e.target.value)} placeholder={sub.unlimitedSeats} className={`mt-1 ${inputClass}`} />
            </div>
            <div>
              <label htmlFor="sub-starts" className={labelClass}>{sub.startsOn}</label>
              <input id="sub-starts" required type="date" value={startsOn} onChange={(e) => setStartsOn(e.target.value)} className={`mt-1 ${inputClass}`} />
            </div>
            <div>
              <label htmlFor="sub-paid" className={labelClass}>{sub.paidThrough}</label>
              <input id="sub-paid" type="date" value={paidThrough} onChange={(e) => setPaidThrough(e.target.value)} className={`mt-1 ${inputClass}`} />
            </div>
            <div className="sm:col-span-2">
              <label htmlFor="sub-notes" className={labelClass}>{sub.notesLabel}</label>
              <input id="sub-notes" maxLength={2000} value={notes} onChange={(e) => setNotes(e.target.value)} className={`mt-1 ${inputClass}`} />
            </div>
            <div className="sm:col-span-2 lg:col-span-3">
              <label htmlFor="sub-reason" className={labelClass}>{sub.reasonLabel}</label>
              <textarea id="sub-reason" required maxLength={500} rows={2} value={reason} onChange={(e) => setReason(e.target.value)} className="mt-1 w-full rounded-sm border border-control bg-surface px-3 py-2 text-sm text-ink" />
            </div>
          </div>
          <div className="mt-4">
            <button type="submit" disabled={working} className="min-h-11 rounded-sm bg-ink px-4 text-sm font-semibold text-canvas hover:bg-inkline disabled:opacity-60">
              {working ? sub.recording : sub.recordSubmit}
            </button>
          </div>
        </form>
      ) : null}

      <div className="border-t border-hairline">
        <div className="border-b border-hairline px-4 py-3">
          <h3 className="text-sm font-semibold text-ink">{sub.historyHeading}</h3>
        </div>
        <div className="overflow-x-auto">
          <table className="w-full min-w-[880px] text-left text-sm">
            <thead className="border-b border-hairline bg-hover text-xs uppercase tracking-[0.08em] text-pebble">
              <tr>
                <th scope="col" className="px-4 py-2.5 font-medium">{sub.version}</th>
                <th scope="col" className="px-4 py-2.5 font-medium">{sub.plan}</th>
                <th scope="col" className="px-4 py-2.5 font-medium">{sub.status}</th>
                <th scope="col" className="px-4 py-2.5 font-medium">{sub.price}</th>
                <th scope="col" className="px-4 py-2.5 font-medium">{sub.seatLimit}</th>
                <th scope="col" className="px-4 py-2.5 font-medium">{sub.paidThrough}</th>
                <th scope="col" className="px-4 py-2.5 font-medium">{sub.recordedBy}</th>
                <th scope="col" className="px-4 py-2.5 font-medium">{sub.recordedAt}</th>
              </tr>
            </thead>
            <tbody className="divide-y divide-hairline">
              {(detail.subscriptionHistory ?? []).map((term) => (
                <tr key={term.version}>
                  <td className="px-4 py-2.5 tabular-nums text-ink">{term.version}</td>
                  <td className="px-4 py-2.5 text-ink">{term.planName}</td>
                  <td className="px-4 py-2.5 text-pebble">{statusText(copy, term.status)}</td>
                  <td className="px-4 py-2.5 tabular-nums text-pebble">{formatIdr(term.priceAmount)}</td>
                  <td className="px-4 py-2.5 tabular-nums text-pebble">{term.seatLimit ?? sub.unlimitedSeats}</td>
                  <td className="px-4 py-2.5 text-pebble">{formatDate(term.paidThrough ?? null, locale, copy.common.notAvailable)}</td>
                  <td className="px-4 py-2.5 text-pebble">{term.recordedByDisplayName}</td>
                  <td className="px-4 py-2.5 text-pebble">{formatDateTime(term.recordedAtUtc, locale, copy.common.notAvailable)}</td>
                </tr>
              ))}
            </tbody>
          </table>
        </div>
        {(detail.subscriptionHistory ?? []).length === 0 ? <p className="px-4 py-6 text-center text-sm text-pebble">{sub.historyEmpty}</p> : null}
      </div>
    </section>
  );
}
