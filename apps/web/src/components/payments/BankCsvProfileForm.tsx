import { useState, type FormEvent } from "react";
import { fetchBankCsvProfile, saveBankCsvProfile, type BankCsvProfile } from "@/lib/api/client";

const canonical: BankCsvProfile = {
  delimiter: ",", dateFormat: "yyyy-MM-dd", decimalSeparator: ".",
  dateColumn: "ValueDate", directionColumn: "Direction", amountColumn: "Amount",
  referenceColumn: "BankReference", debitValue: "DEBIT", creditValue: "CREDIT",
  counterpartyColumn: "Counterparty", descriptionColumn: "Description",
};

export function BankCsvProfileForm({ tenantId, entityId, bankAccountId, indonesian }: {
  tenantId: string; entityId: string; bankAccountId: string; indonesian: boolean;
}) {
  const [profile, setProfile] = useState<BankCsvProfile | null>(null);
  const [busy, setBusy] = useState(false);
  const [notice, setNotice] = useState("");
  const label = (en: string, id: string) => indonesian ? id : en;
  const run = async (action: () => Promise<void>) => {
    setBusy(true);
    setNotice("");
    try { await action(); }
    catch (error) { setNotice(error instanceof Error ? error.message : label("Request failed.", "Permintaan gagal.")); }
    finally { setBusy(false); }
  };
  const save = (value: BankCsvProfile | null) => run(async () => {
    const saved = await saveBankCsvProfile(tenantId, entityId, bankAccountId, value);
    setProfile(saved ?? canonical);
    setNotice(value ? label("CSV mapping saved.", "Pemetaan CSV disimpan.") : label("Default CSV format restored.", "Format CSV standar dipulihkan."));
  });
  const fields = [
    ["dateColumn", label("Date column", "Kolom tanggal")],
    ["directionColumn", label("Direction column", "Kolom arah")],
    ["amountColumn", label("Amount column", "Kolom jumlah")],
    ["referenceColumn", label("Reference column", "Kolom referensi")],
    ["debitValue", label("Debit value", "Nilai debit")],
    ["creditValue", label("Credit value", "Nilai kredit")],
    ["counterpartyColumn", label("Counterparty column (optional)", "Kolom pihak lawan (opsional)")],
    ["descriptionColumn", label("Description column (optional)", "Kolom deskripsi (opsional)")],
  ] as const;
  const fieldValue = (key: (typeof fields)[number][0]) => {
    if (!profile) return "";
    if (profile[key] != null) return profile[key];
    if (key !== "counterpartyColumn" && key !== "descriptionColumn") return "";
    const fallback = canonical[key]!;
    const otherColumns = [profile.dateColumn, profile.directionColumn, profile.amountColumn, profile.referenceColumn,
      key === "counterpartyColumn" ? profile.descriptionColumn : profile.counterpartyColumn];
    return otherColumns.some(column => column?.trim().toLowerCase() === fallback.toLowerCase()) ? "" : fallback;
  };
  const inputClass = "min-h-10 w-full rounded-sm border border-control bg-surface px-2 text-sm text-ink";
  return <div className="w-full border-t border-hairline pt-2">
    {!profile ? <button type="button" className="min-h-10 underline" disabled={busy}
      onClick={() => void run(async () => setProfile(await fetchBankCsvProfile(tenantId, entityId, bankAccountId) ?? canonical))}>
      {label("Edit CSV mapping", "Edit pemetaan CSV")}
    </button> : <form onSubmit={(event: FormEvent) => { event.preventDefault(); void save(profile); }}>
      <fieldset disabled={busy} className="grid gap-2 sm:grid-cols-2 lg:grid-cols-3">
        {([
          ["delimiter", label("Delimiter", "Pemisah kolom"), [",", ";", "\t"]],
          ["decimalSeparator", label("Decimal separator", "Pemisah desimal"), [".", ","]],
          ["dateFormat", label("Date format", "Format tanggal"), ["yyyy-MM-dd", "dd/MM/yyyy", "MM/dd/yyyy", "dd-MM-yyyy"]],
        ] as const).map(([key, title, options]) => <label className="space-y-1" key={key}>
          <span className="block">{title}</span>
          <select className={inputClass} value={profile[key]} onChange={event => setProfile({ ...profile, [key]: event.target.value })}>
            {options.map(option => <option key={option} value={option}>{option === "\t" ? "Tab" : option}</option>)}
          </select>
        </label>)}
        {fields.map(([key, title], index) => <label className="space-y-1" key={key}>
          <span className="block">{title}</span>
          <input className={inputClass} required={index < 6} value={fieldValue(key)}
            onChange={event => setProfile({ ...profile, [key]: event.target.value })} />
        </label>)}
      </fieldset>
      <div className="mt-2 flex flex-wrap gap-3">
        <button type="submit" disabled={busy} className="min-h-10 rounded-sm bg-ink px-3 font-semibold text-canvas">{label("Save mapping", "Simpan pemetaan")}</button>
        <button type="button" disabled={busy} className="min-h-10 underline" onClick={() => void save(null)}>{label("Use default format", "Gunakan format standar")}</button>
        <button type="button" disabled={busy} className="min-h-10 underline" onClick={() => { setProfile(null); setNotice(""); }}>{label("Close", "Tutup")}</button>
      </div>
    </form>}
    <p role="status" className="text-pebble">{notice}</p>
  </div>;
}
