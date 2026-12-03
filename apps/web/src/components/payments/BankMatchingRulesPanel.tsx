import { useState } from "react";
import { bankMatchingRulesApi, type ApiProblemError, type BankMatchingRule, type BankMatchingRuleState } from "@/lib/api/client";
import { useLocale } from "@/lib/i18n/LocaleProvider";

const field = "min-h-10 w-full min-w-0 rounded-sm border border-control bg-surface px-2 text-sm";
const button = "min-h-10 rounded-sm border border-control px-3 font-semibold disabled:opacity-50";
const actions = ["PAYMENT_REFERENCE", "BANK_CHARGE", "BANK_INTEREST"] as const;

export function BankMatchingRulesPanel({ tenantId, entityId, bankAccountId, actor, maker, checker }: {
  tenantId: string; entityId: string; bankAccountId: string; actor: string; maker: boolean; checker: boolean;
}) {
  const { locale } = useLocale();
  const label = (en: string, id: string) => locale === "id-ID" ? id : en;
  const names: Record<string, string> = {
    PAYMENT_REFERENCE: label("Payment reference", "Referensi pembayaran"),
    BANK_CHARGE: label("Bank charge", "Biaya bank"),
    BANK_INTEREST: label("Bank interest", "Bunga bank"),
  };
  const [state, setState] = useState<BankMatchingRuleState>();
  const [draft, setDraft] = useState<BankMatchingRule[]>();
  const [reason, setReason] = useState("");
  const [error, setError] = useState("");
  const [busy, setBusy] = useState(false);
  const api = bankMatchingRulesApi(tenantId, entityId, bankAccountId);

  async function run(action: () => Promise<void>) {
    setBusy(true);
    setError("");
    try { await action(); }
    catch (e) { setError((e as ApiProblemError).detail ?? (e as Error).message); }
    finally { setBusy(false); }
  }

  function move(index: number, change: number) {
    if (!draft || index + change < 0 || index + change >= draft.length) return;
    const reordered = [...draft];
    [reordered[index], reordered[index + change]] = [reordered[index + change], reordered[index]];
    setDraft(reordered);
  }

  function ruleList(rules: BankMatchingRule[]) {
    if (!rules.length) return <p>{label("No rules.", "Belum ada aturan.")}</p>;
    return <ol className="list-decimal space-y-1 pl-5">{rules.map((r, i) =>
      <li key={i} className="break-words">{r.direction} · {r.descriptionContains} → {names[r.action] ?? r.action}</li>)}</ol>;
  }

  const pending = state?.pending;
  return <div className="w-full space-y-2 border-t border-hairline pt-2">
    {!state ? <button className={button} disabled={busy} onClick={() => void run(async () => setState(await api.load()))}>
      {label("Matching rules", "Aturan pencocokan")}
    </button> : <>
      <div className="flex flex-wrap items-center justify-between gap-2">
        <h3 className="font-semibold">{label("Matching rules", "Aturan pencocokan")}</h3>
        <button className={button} disabled={busy} onClick={() => { setState(undefined); setDraft(undefined); setReason(""); }}>
          {label("Close", "Tutup")}
        </button>
      </div>
      <p className="text-pebble">{label("The first matching rule wins. Suggestions never post directly.", "Aturan pertama yang cocok digunakan. Saran tidak langsung dibukukan.")}</p>
      <div className="rounded-sm border border-hairline p-3">
        <p className="mb-1 font-semibold">{label("Active revision", "Revisi aktif")} {state.active?.revision ?? "—"}</p>
        {ruleList(state.active?.rules ?? [])}
      </div>
      {pending && <div className="space-y-2 rounded-sm border border-hairline p-3">
        <p className="font-semibold">{label("Pending revision", "Revisi menunggu")} {pending.revision}</p>
        {ruleList(pending.rules)}
        {checker && pending.requestedByUserId !== actor && <>
          <label className="block">{label("Decision reason", "Alasan keputusan")}
            <input className={field} maxLength={500} value={reason} onChange={(e) => setReason(e.target.value)} />
          </label>
          <div className="flex flex-wrap gap-2">{[true, false].map((approve) =>
            <button key={String(approve)} className={button} disabled={busy || !reason.trim()} onClick={() => void run(async () => {
              const decision = await api.decide(pending.ruleSetId, approve, reason);
              setState({ pending: null, active: approve ? decision : state.active });
              setReason("");
            })}>{approve ? label("Approve revision", "Setujui revisi") : label("Reject revision", "Tolak revisi")}</button>)}</div>
        </>}
      </div>}
      {maker && !pending && (!draft ? <button className={button} onClick={() => setDraft(state.active?.rules ?? [])}>
        {label("Edit rule order", "Edit urutan aturan")}
      </button> : <form className="space-y-2" onSubmit={(e) => {
        e.preventDefault();
        void run(async () => {
          setState({ ...state, pending: await api.propose(draft) });
          setDraft(undefined);
        });
      }}>
        <fieldset disabled={busy} className="space-y-2">
          {draft.map((rule, i) => <div key={i} className="grid gap-2 rounded-sm border border-hairline p-2 sm:grid-cols-2">
            <label>{label("Description contains", "Deskripsi berisi")} {i + 1}
              <input className={field} required maxLength={120} value={rule.descriptionContains} onChange={(e) =>
                setDraft(draft.map((item, index) => index === i ? { ...item, descriptionContains: e.target.value } : item))} />
            </label>
            <label>{label("Action", "Tindakan")} {i + 1}
              <select className={field} value={rule.action} onChange={(e) => {
                const action = e.target.value;
                setDraft(draft.map((item, index) => index === i ? { ...item, action, direction: action === "BANK_INTEREST" ? "CREDIT" : "DEBIT" } : item));
              }}>{actions.map((action) => <option key={action} value={action}>{names[action]}</option>)}</select>
            </label>
            <div className="flex flex-wrap gap-2 sm:col-span-2">
              <button type="button" className={button} disabled={i === 0} onClick={() => move(i, -1)}>{label("Move up", "Naik")}</button>
              <button type="button" className={button} disabled={i + 1 === draft.length} onClick={() => move(i, 1)}>{label("Move down", "Turun")}</button>
              <button type="button" className={button} onClick={() => setDraft(draft.filter((_, index) => i !== index))}>{label("Remove", "Hapus")}</button>
            </div>
          </div>)}
          <div className="flex flex-wrap gap-2">
            <button type="button" className={button} disabled={draft.length >= 50} onClick={() =>
              setDraft([...draft, { action: "PAYMENT_REFERENCE", direction: "DEBIT", descriptionContains: "" }])}>{label("Add rule", "Tambah aturan")}</button>
            <button className={button}>{label("Propose revision", "Usulkan revisi")}</button>
            <button type="button" className={button} onClick={() => setDraft(undefined)}>{label("Cancel", "Batal")}</button>
          </div>
        </fieldset>
      </form>)}
    </>}
    {error && <p role="alert" className="break-words">{error}</p>}
  </div>;
}
