"use client";

import React, { useEffect, useState } from "react";
import Link from "next/link";
import { useLocale } from "@/lib/i18n/LocaleProvider";
import { useAssistantMessages } from "@/lib/i18n/assistantMessages";
import { assistantApi, type AssistantProposalSummaryDto } from "@/lib/api/assistant";
import { useAskAthera } from "./AskAtheraProvider";

function fill(template: string, key: string, value: string | number) {
  return template.replaceAll(`{${key}}`, String(value));
}

function SavedLine({
  base,
  proposal,
  tenantId,
  entityId,
  label,
}: {
  base: string;
  proposal: AssistantProposalSummaryDto;
  tenantId: string;
  entityId: string;
  label: string;
}) {
  const [recordId, setRecordId] = useState<string | null>(null);
  useEffect(() => {
    let active = true;
    assistantApi(tenantId, entityId)
      .proposal(proposal.proposalId)
      .then((detail) => {
        if (active) setRecordId(detail.resultRecordId ?? null);
      })
      .catch(() => {});
    return () => {
      active = false;
    };
  }, [tenantId, entityId, proposal.proposalId]);
  if (!recordId) return <p className="mt-2 text-xs text-pebble">{label}</p>;
  return (
    <p className="mt-2 text-xs text-pebble">
      <Link
        href={`${base}/sales-orders?open=${recordId}`}
        className="font-medium text-cobalt-deep underline underline-offset-2 hover:text-cobalt"
      >
        {label}
      </Link>
    </p>
  );
}

export function DraftCard({
  proposal,
  tenantId,
  entityId,
  docked,
  onReview,
}: {
  proposal: AssistantProposalSummaryDto;
  tenantId: string;
  entityId: string;
  docked: boolean;
  onReview: (proposalId: string) => void;
}) {
  void docked;
  const { locale } = useLocale();
  const m = useAssistantMessages(locale);
  const ask = useAskAthera();
  const [dismissing, setDismissing] = useState(false);
  const [dismissError, setDismissError] = useState(false);

  const base = `/w/${tenantId}/${entityId}`;
  const lines = Number(proposal.lineCount);
  const attention = Number(proposal.attentionCount);

  if (proposal.status === "CONFIRMED") {
    return <SavedLine base={base} proposal={proposal} tenantId={tenantId} entityId={entityId} label={fill(m.draftSaved, "number", proposal.resultRecordNumber ?? "")} />;
  }
  if (proposal.status === "DISMISSED") {
    return <p className="mt-2 text-xs text-pebble">{m.draftDismissed}</p>;
  }

  async function dismiss() {
    setDismissing(true);
    setDismissError(false);
    try {
      await assistantApi(tenantId, entityId).dismissProposal(proposal.proposalId);
      ask.updateProposal(proposal.proposalId, { status: "DISMISSED" });
    } catch {
      setDismissError(true);
    } finally {
      setDismissing(false);
    }
  }

  return (
    <div className="mt-3 rounded-md border border-cobalt-line bg-cobalt-wash px-3.5 py-3">
      <div className="flex items-baseline gap-2">
        <h3 className="text-xs font-semibold text-cobalt-deep">{m.draftTitle}</h3>
        <span className="text-xs text-pebble">{m.draftAwaiting}</span>
      </div>
      {proposal.customerReference || proposal.customerName ? (
        <p className="mt-0.5 truncate text-xs text-ink">
          {[proposal.customerReference, proposal.customerName].filter(Boolean).join(" · ")}
        </p>
      ) : null}
      <p className="mt-0.5 text-xs text-pebble">
        {attention > 0
          ? fill(fill(m.draftMeta, "lines", lines), "attention", attention)
          : fill(m.draftMetaClean, "lines", lines)}
      </p>
      <div className="mt-2 flex items-center gap-2">
        <button
          type="button"
          onClick={() => onReview(proposal.proposalId)}
          className="inline-flex h-7 items-center rounded-sm border border-ink bg-ink px-2.5 text-xs font-medium text-canvas shadow-primary hover:border-inkline hover:bg-inkline"
        >
          {m.reviewDraft}
        </button>
        <button
          type="button"
          disabled={dismissing}
          onClick={() => void dismiss()}
          className="inline-flex h-7 items-center rounded-sm px-2.5 text-xs font-medium text-pebble hover:bg-hover hover:text-ink disabled:opacity-50"
        >
          {m.dismissDraft}
        </button>
      </div>
      {dismissError ? (
        <p role="alert" className="mt-1.5 text-xs text-danger">{m.dismissFailed}</p>
      ) : null}
    </div>
  );
}
