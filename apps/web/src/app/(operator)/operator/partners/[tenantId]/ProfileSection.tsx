"use client";

import React, { useState } from "react";
import {
  ApiProblemError,
  updateOperatorPartnerProfile,
  type OperatorRosterResponse,
  type OperatorWorkspaceProfile,
} from "@/lib/api/client";
import type { OperatorDict } from "@/lib/i18n/operatorMessages";

const inputClass = "min-h-11 w-full rounded-sm border border-control bg-surface px-3 text-sm text-ink focus:border-ink focus:outline-none";
const labelClass = "block text-sm font-medium text-ink";

export function ProfileSection({
  copy,
  tenantId,
  profile,
  operators,
  onSaved,
}: {
  copy: OperatorDict;
  tenantId: string;
  profile: OperatorWorkspaceProfile | null;
  operators: OperatorRosterResponse | null;
  onSaved: () => void;
}) {
  const ps = copy.profileSection;
  const [editing, setEditing] = useState(false);
  const [legalName, setLegalName] = useState("");
  const [contactName, setContactName] = useState("");
  const [contactEmail, setContactEmail] = useState("");
  const [contactPhone, setContactPhone] = useState("");
  const [accountOwnerUserId, setAccountOwnerUserId] = useState("");
  const [notes, setNotes] = useState("");
  const [reason, setReason] = useState("");
  const [saving, setSaving] = useState(false);
  const [errorCode, setErrorCode] = useState<string | null>(null);
  const [savedNotice, setSavedNotice] = useState(false);

  function startEdit() {
    setLegalName(profile?.legalName ?? "");
    setContactName(profile?.contactName ?? "");
    setContactEmail(profile?.contactEmail ?? "");
    setContactPhone(profile?.contactPhone ?? "");
    setAccountOwnerUserId(profile?.accountOwnerUserId ?? "");
    setNotes(profile?.notes ?? "");
    setReason("");
    setErrorCode(null);
    setSavedNotice(false);
    setEditing(true);
  }

  async function save(event: React.FormEvent<HTMLFormElement>) {
    event.preventDefault();
    if (!reason.trim()) {
      setErrorCode("reason_required");
      return;
    }
    setSaving(true);
    setErrorCode(null);
    try {
      await updateOperatorPartnerProfile(tenantId, {
        legalName: legalName.trim(),
        contactName: contactName.trim(),
        contactEmail: contactEmail.trim(),
        contactPhone: contactPhone.trim() || null,
        accountOwnerUserId: accountOwnerUserId || null,
        notes: notes.trim() || null,
        expectedVersion: Number(profile?.version ?? 0),
        reason: reason.trim(),
      });
      setEditing(false);
      setSavedNotice(true);
      onSaved();
    } catch (err) {
      setErrorCode((err as ApiProblemError).errorCode ?? "unknown");
    } finally {
      setSaving(false);
    }
  }

  return (
    <section className="rounded-md border border-hairline bg-surface">
      <div className="flex items-center justify-between border-b border-hairline px-4 py-3">
        <h2 className="text-base font-semibold text-ink">{ps.heading}</h2>
        {!editing ? (
          <button type="button" onClick={startEdit} className="inline-flex min-h-9 items-center rounded-sm border border-control px-3 text-sm font-semibold text-ink hover:bg-hover">
            {ps.edit}
          </button>
        ) : null}
      </div>
      {savedNotice && !editing ? <p role="status" className="px-4 pt-3 text-sm text-pebble">{ps.saved}</p> : null}
      {editing ? (
        <form onSubmit={save} className="grid gap-4 p-4 sm:grid-cols-2">
          <div>
            <label htmlFor="pf-legal" className={labelClass}>{ps.legalName}</label>
            <input id="pf-legal" required value={legalName} onChange={(e) => setLegalName(e.target.value)} className={`mt-1 ${inputClass}`} />
          </div>
          <div>
            <label htmlFor="pf-contact" className={labelClass}>{ps.contactName}</label>
            <input id="pf-contact" required value={contactName} onChange={(e) => setContactName(e.target.value)} className={`mt-1 ${inputClass}`} />
          </div>
          <div>
            <label htmlFor="pf-email" className={labelClass}>{ps.contactEmail}</label>
            <input id="pf-email" type="email" required value={contactEmail} onChange={(e) => setContactEmail(e.target.value)} className={`mt-1 ${inputClass}`} />
          </div>
          <div>
            <label htmlFor="pf-phone" className={labelClass}>{ps.contactPhone}</label>
            <input id="pf-phone" type="tel" value={contactPhone} onChange={(e) => setContactPhone(e.target.value)} className={`mt-1 ${inputClass}`} />
          </div>
          <div>
            <label htmlFor="pf-owner" className={labelClass}>{ps.accountOwner}</label>
            <select id="pf-owner" value={accountOwnerUserId} onChange={(e) => setAccountOwnerUserId(e.target.value)} className={`mt-1 ${inputClass}`}>
              <option value="">{copy.onboarding.accountOwnerNone}</option>
              {(operators?.operators ?? []).filter((op) => op.status === "ACTIVE").map((op) => (
                <option key={op.userId} value={op.userId}>{op.displayName} ({op.email})</option>
              ))}
            </select>
          </div>
          <div className="sm:col-span-2">
            <label htmlFor="pf-notes" className={labelClass}>{ps.notes}</label>
            <textarea id="pf-notes" rows={3} maxLength={4000} value={notes} onChange={(e) => setNotes(e.target.value)} className="mt-1 w-full rounded-sm border border-control bg-surface px-3 py-2 text-sm text-ink focus:border-ink focus:outline-none" />
          </div>
          <div className="sm:col-span-2">
            <label htmlFor="pf-reason" className={labelClass}>{ps.reasonLabel}</label>
            <textarea id="pf-reason" required rows={2} maxLength={500} value={reason} onChange={(e) => setReason(e.target.value)} className="mt-1 w-full rounded-sm border border-control bg-surface px-3 py-2 text-sm text-ink focus:border-ink focus:outline-none" />
          </div>
          {errorCode ? (
            <p role="alert" className="text-sm text-danger sm:col-span-2">{copy.errors[errorCode] ?? copy.errors.unknown}</p>
          ) : null}
          <div className="flex flex-wrap gap-2 sm:col-span-2">
            <button type="submit" disabled={saving} className="inline-flex min-h-11 items-center rounded-sm bg-ink px-5 text-sm font-semibold text-canvas hover:bg-inkline disabled:opacity-50">
              {saving ? ps.saving : ps.save}
            </button>
            <button type="button" disabled={saving} onClick={() => setEditing(false)} className="inline-flex min-h-11 items-center rounded-sm border border-hairline bg-surface px-5 text-sm font-semibold text-ink hover:bg-hover disabled:opacity-50">
              {ps.cancel}
            </button>
          </div>
        </form>
      ) : profile ? (
        <dl className="grid gap-x-6 gap-y-3 p-4 sm:grid-cols-2">
          {[
            [ps.legalName, profile.legalName],
            [ps.contactName, profile.contactName],
            [ps.contactEmail, profile.contactEmail],
            [ps.contactPhone, profile.contactPhone ?? copy.common.notAvailable],
            [ps.accountOwner, profile.accountOwnerDisplayName ?? copy.onboarding.accountOwnerNone],
            [ps.notes, profile.notes ?? copy.common.notAvailable],
          ].map(([label, value]) => (
            <div key={String(label)}>
              <dt className="text-xs font-medium uppercase tracking-[0.08em] text-pebble">{label}</dt>
              <dd className="mt-1 text-sm text-ink">{value}</dd>
            </div>
          ))}
        </dl>
      ) : (
        <p className="px-4 py-8 text-center text-sm text-pebble">{ps.empty}</p>
      )}
    </section>
  );
}
