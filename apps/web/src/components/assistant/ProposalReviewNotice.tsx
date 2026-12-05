"use client";

import React from "react";
import { ExternalLink } from "lucide-react";
import { useLocale } from "@/lib/i18n/LocaleProvider";
import { useAssistantMessages } from "@/lib/i18n/assistantMessages";
import { assistantApi } from "@/lib/api/assistant";

export type ProposalPayload = {
  source?: { attachmentId?: string; fileName?: string; pages?: number; methods?: string[] };
  document?: {
    buyerName?: string | null;
    supplierName?: string | null;
    poNumber?: string | null;
    poDate?: string | null;
    requestedDeliveryDate?: string | null;
    paymentTerms?: string | null;
    deliveryAddress?: string | null;
    currency?: string | null;
    notes?: string | null;
    subtotal?: string | null;
    taxAmount?: string | null;
    total?: string | null;
  };
  draft?: {
    customerPartnerId?: string | null;
    customerReference?: string | null;
    requestedDeliveryDate?: string | null;
    deliveryAddress?: string | null;
    paymentTermsDays?: number | null;
    notes?: string | null;
    lines?: {
      printed?: {
        lineNumber?: string | null;
        itemCode?: string | null;
        description?: string | null;
        quantity?: string | null;
        unit?: string | null;
        unitPrice?: string | null;
        amount?: string | null;
      };
      itemId?: string | null;
      itemCandidates?: { itemId: string; itemCode?: string; name?: string }[];
      matchedBy?: string | null;
      orderedUomId?: string | null;
      orderedQuantity?: string | null;
      unitPrice?: string | null;
      flags?: string[];
    }[];
  };
  warnings?: string[];
};

function fill(template: string, tokens: Record<string, string | number | null | undefined>) {
  let out = template;
  for (const [key, value] of Object.entries(tokens)) {
    out = out.replaceAll(`{${key}}`, value == null ? "" : String(value));
  }
  return out;
}

export function useProposalMessages() {
  const { locale } = useLocale();
  return useAssistantMessages(locale);
}

export function ProposalReviewNotice({
  tenantId,
  entityId,
  fileName,
  payload,
}: {
  tenantId: string;
  entityId: string;
  fileName: string;
  payload: ProposalPayload;
}) {
  const m = useProposalMessages();
  const doc = payload.document ?? {};
  const warnings = payload.warnings ?? [];
  const attachmentId = payload.source?.attachmentId;

  const rows: [string, string | null | undefined][] = [
    [m.printedLabels.customer, doc.buyerName],
    [m.printedLabels.orderNumber, doc.poNumber],
    [m.printedLabels.orderDate, doc.poDate],
    [m.printedLabels.requestedDelivery, doc.requestedDeliveryDate],
    [m.printedLabels.paymentTerms, doc.paymentTerms],
    [m.printedLabels.deliverTo, doc.deliveryAddress],
    [m.printedLabels.currency, doc.currency],
    [m.printedLabels.subtotal, doc.subtotal],
    [m.printedLabels.tax, doc.taxAmount],
    [m.printedLabels.total, doc.total],
  ];

  return (
    <section className="rounded-md border border-cobalt-line bg-cobalt-wash px-4 py-3" aria-label={fill(m.reviewTitle, { file: fileName })}>
      <h2 className="text-sm font-semibold text-ink">{fill(m.reviewTitle, { file: fileName })}</h2>
      <p className="mt-1 text-xs leading-relaxed text-ink">{m.reviewLead}</p>
      {attachmentId ? (
        <a
          href={assistantApi(tenantId, entityId).attachmentContentUrl(attachmentId)}
          target="_blank"
          rel="noopener noreferrer"
          className="mt-1.5 inline-flex items-center gap-1 text-xs font-medium text-cobalt-deep underline underline-offset-2 hover:text-cobalt"
        >
          {m.openSource}
          <ExternalLink className="h-3 w-3" strokeWidth={1.75} aria-hidden="true" />
        </a>
      ) : null}
      {warnings.length > 0 ? (
        <ul className="mt-2 list-disc space-y-0.5 pl-4 text-xs text-ink">
          {warnings.map((warning) => (
            <li key={warning}>
              {fill(m.proposalWarnings[warning as keyof typeof m.proposalWarnings] ?? warning, {
                name: doc.buyerName ?? "",
                currency: doc.currency ?? "",
              })}
            </li>
          ))}
        </ul>
      ) : null}
      <p className="mt-2 text-xs text-pebble">{m.taxNote}</p>
      <h3 className="mt-3 text-xs font-semibold text-pebble">{m.printedHeading}</h3>
      <dl className="mt-1 grid grid-cols-1 gap-x-4 gap-y-1 text-xs sm:grid-cols-2">
        {rows
          .filter(([, value]) => value != null && value !== "")
          .map(([label, value]) => (
            <div key={label} className="flex gap-2">
              <dt className="shrink-0 text-pebble">{label}</dt>
              <dd className="min-w-0 flex-1 text-ink">{value}</dd>
            </div>
          ))}
      </dl>
    </section>
  );
}
