"use client";

import React, { useEffect, useState } from "react";
import Link from "next/link";
import { ArrowLeft, Copy, Check } from "lucide-react";
import {
  ApiProblemError,
  createOperatorPartner,
  fetchOperatorOperators,
  type CreateOperatorPartnerResponse,
  type OperatorRosterResponse,
} from "@/lib/api/client";
import { OPERATOR_MESSAGES } from "@/lib/i18n/operatorMessages";
import { useLocale } from "@/lib/i18n/LocaleProvider";

const inputClass = "min-h-11 w-full rounded-sm border border-control bg-surface px-3 text-sm text-ink focus:border-ink focus:outline-none";
const labelClass = "block text-sm font-medium text-ink";
const sectionClass = "rounded-md border border-hairline bg-surface p-5";

export default function OperatorNewPartnerPage() {
  const { locale } = useLocale();
  const copy = OPERATOR_MESSAGES[locale];
  const onb = copy.onboarding;

  const [operators, setOperators] = useState<OperatorRosterResponse | null>(null);
  const [tenantCode, setTenantCode] = useState("");
  const [tenantName, setTenantName] = useState("");
  const [entityCode, setEntityCode] = useState("");
  const [entityName, setEntityName] = useState("");
  const [npwp, setNpwp] = useState("");
  const [legalName, setLegalName] = useState("");
  const [contactName, setContactName] = useState("");
  const [contactEmail, setContactEmail] = useState("");
  const [contactPhone, setContactPhone] = useState("");
  const [accountOwnerUserId, setAccountOwnerUserId] = useState("");
  const [notes, setNotes] = useState("");
  const [adminEmail, setAdminEmail] = useState("");
  const [adminDisplayName, setAdminDisplayName] = useState("");
  const [reason, setReason] = useState("");
  const [submitting, setSubmitting] = useState(false);
  const [errorCode, setErrorCode] = useState<string | null>(null);
  const [receipt, setReceipt] = useState<CreateOperatorPartnerResponse | null>(null);
  const [copied, setCopied] = useState(false);

  useEffect(() => {
    fetchOperatorOperators().then(setOperators).catch(() => {});
  }, []);

  async function handleSubmit(event: React.FormEvent<HTMLFormElement>) {
    event.preventDefault();
    setErrorCode(null);
    setSubmitting(true);
    try {
      const result = await createOperatorPartner({
        tenantCode: tenantCode.trim(),
        tenantName: tenantName.trim(),
        entityCode: entityCode.trim(),
        entityName: entityName.trim(),
        npwp: npwp.trim() || null,
        profile: {
          legalName: legalName.trim(),
          contactName: contactName.trim(),
          contactEmail: contactEmail.trim(),
          contactPhone: contactPhone.trim() || null,
          accountOwnerUserId: accountOwnerUserId || null,
          notes: notes.trim() || null,
        },
        admin: { email: adminEmail.trim(), displayName: adminDisplayName.trim() },
        reason: reason.trim(),
      });
      setReceipt(result);
    } catch (err) {
      setErrorCode((err as ApiProblemError).errorCode ?? "unknown");
    } finally {
      setSubmitting(false);
    }
  }

  async function copyLink() {
    if (!receipt) return;
    try {
      await navigator.clipboard.writeText(receipt.setupLink);
      setCopied(true);
      setTimeout(() => setCopied(false), 2000);
    } catch {
      // clipboard unavailable; user copies manually
    }
  }

  if (receipt) {
    return (
      <div className="mx-auto max-w-2xl space-y-5">
        <section className="rounded-md border border-hairline bg-surface p-6" data-testid="receipt-panel">
          <h1 className="font-display text-2xl font-medium tracking-[-0.02em] text-ink">{onb.receiptTitle}</h1>
          <p className="mt-2 text-sm leading-relaxed text-pebble">{onb.receiptBody}</p>
          <div className="mt-5 flex flex-wrap items-center gap-2 rounded-sm border border-hairline bg-hover px-3 py-2">
            <span className="min-w-0 flex-1 truncate font-code text-[13px] text-ink" data-testid="setup-link">
              {receipt.setupLink}
            </span>
            <button
              type="button"
              onClick={() => void copyLink()}
              className="inline-flex min-h-9 items-center gap-1.5 rounded-sm bg-ink px-3 text-sm font-semibold text-canvas hover:bg-inkline"
            >
              {copied ? <Check className="h-4 w-4" strokeWidth={1.75} aria-hidden="true" /> : <Copy className="h-4 w-4" strokeWidth={1.75} aria-hidden="true" />}
              {copied ? onb.copied : onb.copyLink}
            </button>
          </div>
          <p className="mt-3 text-sm leading-relaxed text-pebble">{onb.receiptExpiry}</p>
          <div className="mt-6 flex gap-2">
            <Link href={`/operator/partners/${receipt.tenantId}`} className="inline-flex min-h-11 items-center rounded-sm bg-ink px-5 text-sm font-semibold text-canvas hover:bg-inkline">
              {onb.receiptDone}
            </Link>
          </div>
        </section>
      </div>
    );
  }

  return (
    <div className="mx-auto max-w-3xl space-y-5">
      <div>
        <Link href="/operator" className="inline-flex items-center gap-1.5 text-sm font-medium text-pebble hover:text-ink">
          <ArrowLeft className="h-4 w-4" strokeWidth={1.75} aria-hidden="true" />
          {copy.common.back}
        </Link>
        <h1 className="mt-3 font-display text-2xl font-medium tracking-[-0.02em] text-ink">{onb.heading}</h1>
        <p className="mt-1 max-w-3xl text-sm leading-relaxed text-pebble">{onb.lead}</p>
      </div>

      {errorCode ? (
        <p role="alert" className="rounded-sm border border-danger/30 bg-danger-wash px-3 py-2 text-sm text-danger">
          {copy.errors[errorCode] ?? copy.errors.unknown}
        </p>
      ) : null}

      <form onSubmit={handleSubmit} className="space-y-5">
        <section className={sectionClass} aria-label={onb.workspaceSection}>
          <h2 className="text-base font-semibold text-ink">{onb.workspaceSection}</h2>
          <div className="mt-4 grid gap-4 sm:grid-cols-2">
            <div>
              <label htmlFor="np-tenant-code" className={labelClass}>{onb.tenantCode}</label>
              <input id="np-tenant-code" required minLength={2} maxLength={32} value={tenantCode} onChange={(e) => setTenantCode(e.target.value)} className={`mt-1 ${inputClass}`} />
            </div>
            <div>
              <label htmlFor="np-tenant-name" className={labelClass}>{onb.tenantName}</label>
              <input id="np-tenant-name" required value={tenantName} onChange={(e) => setTenantName(e.target.value)} className={`mt-1 ${inputClass}`} />
            </div>
          </div>
        </section>

        <section className={sectionClass} aria-label={onb.entitySection}>
          <h2 className="text-base font-semibold text-ink">{onb.entitySection}</h2>
          <div className="mt-4 grid gap-4 sm:grid-cols-2">
            <div>
              <label htmlFor="np-entity-code" className={labelClass}>{onb.entityCode}</label>
              <input id="np-entity-code" required minLength={2} maxLength={32} value={entityCode} onChange={(e) => setEntityCode(e.target.value)} className={`mt-1 ${inputClass}`} />
            </div>
            <div>
              <label htmlFor="np-entity-name" className={labelClass}>{onb.entityName}</label>
              <input id="np-entity-name" required value={entityName} onChange={(e) => setEntityName(e.target.value)} className={`mt-1 ${inputClass}`} />
            </div>
            <div className="sm:col-span-2">
              <label htmlFor="np-npwp" className={labelClass}>{onb.npwp}</label>
              <input id="np-npwp" value={npwp} onChange={(e) => setNpwp(e.target.value)} className={`mt-1 ${inputClass}`} aria-describedby="np-npwp-hint" />
              <p id="np-npwp-hint" className="mt-1 text-xs text-pebble">{onb.npwpHint}</p>
            </div>
          </div>
        </section>

        <section className={sectionClass} aria-label={onb.profileSection}>
          <h2 className="text-base font-semibold text-ink">{onb.profileSection}</h2>
          <div className="mt-4 grid gap-4 sm:grid-cols-2">
            <div>
              <label htmlFor="np-legal-name" className={labelClass}>{onb.legalName}</label>
              <input id="np-legal-name" required value={legalName} onChange={(e) => setLegalName(e.target.value)} className={`mt-1 ${inputClass}`} />
            </div>
            <div>
              <label htmlFor="np-contact-name" className={labelClass}>{onb.contactName}</label>
              <input id="np-contact-name" required value={contactName} onChange={(e) => setContactName(e.target.value)} className={`mt-1 ${inputClass}`} />
            </div>
            <div>
              <label htmlFor="np-contact-email" className={labelClass}>{onb.contactEmail}</label>
              <input id="np-contact-email" type="email" required value={contactEmail} onChange={(e) => setContactEmail(e.target.value)} className={`mt-1 ${inputClass}`} />
            </div>
            <div>
              <label htmlFor="np-contact-phone" className={labelClass}>{onb.contactPhone}</label>
              <input id="np-contact-phone" type="tel" value={contactPhone} onChange={(e) => setContactPhone(e.target.value)} className={`mt-1 ${inputClass}`} />
            </div>
            <div>
              <label htmlFor="np-account-owner" className={labelClass}>{onb.accountOwner}</label>
              <select id="np-account-owner" value={accountOwnerUserId} onChange={(e) => setAccountOwnerUserId(e.target.value)} className={`mt-1 ${inputClass}`}>
                <option value="">{onb.accountOwnerNone}</option>
                {(operators?.operators ?? []).filter((op) => op.status === "ACTIVE").map((op) => (
                  <option key={op.userId} value={op.userId}>{op.displayName} ({op.email})</option>
                ))}
              </select>
            </div>
            <div className="sm:col-span-2">
              <label htmlFor="np-notes" className={labelClass}>{onb.notes}</label>
              <textarea id="np-notes" rows={3} maxLength={4000} value={notes} onChange={(e) => setNotes(e.target.value)} className="mt-1 w-full rounded-sm border border-control bg-surface px-3 py-2 text-sm text-ink focus:border-ink focus:outline-none" />
            </div>
          </div>
        </section>

        <section className={sectionClass} aria-label={onb.adminSection}>
          <h2 className="text-base font-semibold text-ink">{onb.adminSection}</h2>
          <div className="mt-4 grid gap-4 sm:grid-cols-2">
            <div>
              <label htmlFor="np-admin-email" className={labelClass}>{onb.adminEmail}</label>
              <input id="np-admin-email" type="email" required value={adminEmail} onChange={(e) => setAdminEmail(e.target.value)} className={`mt-1 ${inputClass}`} />
            </div>
            <div>
              <label htmlFor="np-admin-name" className={labelClass}>{onb.adminDisplayName}</label>
              <input id="np-admin-name" required value={adminDisplayName} onChange={(e) => setAdminDisplayName(e.target.value)} className={`mt-1 ${inputClass}`} />
            </div>
          </div>
        </section>

        <section className={sectionClass} aria-label={onb.reasonSection}>
          <h2 className="text-base font-semibold text-ink">{onb.reasonSection}</h2>
          <div className="mt-4">
            <label htmlFor="np-reason" className={labelClass}>{onb.reason}</label>
            <textarea id="np-reason" required rows={2} minLength={1} maxLength={500} value={reason} onChange={(e) => setReason(e.target.value)} className="mt-1 w-full rounded-sm border border-control bg-surface px-3 py-2 text-sm text-ink focus:border-ink focus:outline-none" aria-describedby="np-reason-hint" />
            <p id="np-reason-hint" className="mt-1 text-xs text-pebble">{onb.reasonHint}</p>
          </div>
        </section>

        <div className="flex flex-wrap gap-2">
          <button type="submit" disabled={submitting} className="inline-flex min-h-11 items-center rounded-sm bg-ink px-5 text-sm font-semibold text-canvas hover:bg-inkline disabled:cursor-not-allowed disabled:opacity-50">
            {submitting ? onb.submitting : onb.submit}
          </button>
          <Link href="/operator" className="inline-flex min-h-11 items-center rounded-sm border border-hairline bg-surface px-5 text-sm font-semibold text-ink hover:bg-hover">
            {onb.cancel}
          </Link>
        </div>
      </form>
    </div>
  );
}
