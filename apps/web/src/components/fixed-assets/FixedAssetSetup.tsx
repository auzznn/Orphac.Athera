import type { FixedAssetClassDto, FixedAssetPolicyDto, GlAccountDto, fixedAssetsApi } from "@/lib/api/client";

export const assetField = "mt-1 min-h-10 w-full rounded-sm border border-control bg-surface px-3 text-sm text-ink";
export const assetButton = "min-h-10 rounded-sm border border-control bg-surface px-3 text-xs font-semibold text-ink hover:bg-canvas disabled:opacity-50";
export const assetPrimary = "min-h-10 rounded-sm bg-ink px-3 text-xs font-semibold text-canvas hover:bg-inkline disabled:opacity-50";
export const assetCard = "rounded-md border border-hairline bg-surface p-4";
export const dataValue = (data: FormData, key: string) => String(data.get(key) ?? "").trim();

type Translation = (id: string, en: string) => string;
type Api = ReturnType<typeof fixedAssetsApi>;

export function FixedAssetSetup({
  api, accounts, classes, policies, currency, tr, busy, money, submit,
}: {
  api: Api;
  accounts: GlAccountDto[];
  classes: FixedAssetClassDto[];
  policies: FixedAssetPolicyDto[];
  currency: string;
  tr: Translation;
  busy: boolean;
  money: (amount: string | number) => string;
  submit: (action: () => Promise<unknown>) => void;
}) {
  const roles = [
    { field: "costAccountId", label: tr("Nilai perolehan aset", "Asset cost account"), type: "ASSET", category: "FIXED_ASSET_CONTROL" },
    { field: "accumulatedDepreciationAccountId", label: tr("Akumulasi penyusutan", "Accumulated depreciation"), type: "ASSET", category: "FIXED_ASSET_CONTRA" },
    { field: "accumulatedImpairmentAccountId", label: tr("Akumulasi penurunan nilai", "Accumulated impairment"), type: "ASSET", category: "FIXED_ASSET_CONTRA" },
    { field: "depreciationExpenseAccountId", label: tr("Beban penyusutan", "Depreciation expense"), type: "EXPENSE" },
    { field: "impairmentExpenseAccountId", label: tr("Beban penurunan nilai", "Impairment expense"), type: "EXPENSE" },
    { field: "disposalClearingAccountId", label: tr("Akun perantara pelepasan", "Disposal clearing"), type: "ASSET", category: "GENERAL" },
    { field: "disposalGainAccountId", label: tr("Laba pelepasan", "Disposal gain"), type: "REVENUE" },
    { field: "disposalLossAccountId", label: tr("Rugi pelepasan", "Disposal loss"), type: "EXPENSE" },
  ] as const;

  return (
    <details className={assetCard}>
      <summary className="cursor-pointer text-sm font-semibold">{tr("Kelas dan kebijakan aset", "Asset classes and policy")}</summary>
      <div className="mt-4 grid gap-6 xl:grid-cols-[2fr_1fr]">
        <section className="space-y-3">
          <h3 className="text-sm font-semibold">{tr("Kelas aset", "Asset classes")}</h3>
          {classes.length > 0 && (
            <ul className="divide-y divide-hairline border-y border-hairline">
              {classes.map((item) => <li className="py-2 text-sm" key={item.classId}>
                <span className="font-semibold">{item.code}</span> · {item.name} · {item.defaultLifeMonths} {tr("bulan", "months")}
              </li>)}
            </ul>
          )}
          <p className="text-xs text-pebble">{tr("Buat akun kontrol aset tetap dan akun kontra pada Bagan Akun sebelum menambah kelas.",
            "Create fixed asset control and contra accounts in Chart of Accounts before adding a class.")}</p>
          <form className="grid gap-3 text-xs sm:grid-cols-2" onSubmit={(event) => {
            event.preventDefault();
            const form = event.currentTarget;
            const data = new FormData(form);
            submit(async () => {
              await api.createClass({
                code: dataValue(data, "code"), name: dataValue(data, "name"), defaultLifeMonths: Number(dataValue(data, "life")),
                costAccountId: dataValue(data, "costAccountId"),
                accumulatedDepreciationAccountId: dataValue(data, "accumulatedDepreciationAccountId"),
                depreciationExpenseAccountId: dataValue(data, "depreciationExpenseAccountId"),
                accumulatedImpairmentAccountId: dataValue(data, "accumulatedImpairmentAccountId"),
                impairmentExpenseAccountId: dataValue(data, "impairmentExpenseAccountId"),
                disposalClearingAccountId: dataValue(data, "disposalClearingAccountId"),
                disposalGainAccountId: dataValue(data, "disposalGainAccountId"),
                disposalLossAccountId: dataValue(data, "disposalLossAccountId"),
              });
              form.reset();
            });
          }}>
            <label>{tr("Kode kelas", "Class code")}<input className={assetField} name="code" required maxLength={32} /></label>
            <label>{tr("Nama kelas", "Class name")}<input className={assetField} name="name" required maxLength={120} /></label>
            <label>{tr("Umur manfaat (bulan)", "Useful life (months)")}
              <input className={assetField} name="life" type="number" min="2" max="1200" step="1" required />
            </label>
            {roles.map((role) => (
              <label key={role.field}>{role.label}
                <select className={assetField} name={role.field} required defaultValue="">
                  <option value="">{tr("Pilih akun", "Select an account")}</option>
                  {accounts.filter((account) => account.status === "ACTIVE" && account.allowPosting && account.accountType === role.type &&
                    ("category" in role ? account.accountCategory === role.category : !account.isControlAccount))
                    .map((account) => <option key={account.accountId} value={account.accountId}>{account.accountCode} · {account.name}</option>)}
                </select>
              </label>
            ))}
            <div className="sm:col-span-2"><button className={assetPrimary} disabled={busy}>{tr("Tambah kelas", "Add class")}</button></div>
          </form>
        </section>
        <section className="space-y-3">
          <h3 className="text-sm font-semibold">{tr("Kebijakan kapitalisasi", "Capitalization policy")}</h3>
          <p className="text-xs text-pebble">{currency === "IDR"
            ? tr("Bawaan IDR Rp5.000.000 atau lebih, dengan umur manfaat lebih dari 12 bulan.", "IDR default is Rp5,000,000 or more with a useful life over 12 months.")
            : tr("Tetapkan ambang batas dalam mata uang fungsional entitas.", "Set a threshold in the entity’s functional currency.")}</p>
          {policies.map((policy) => <p key={policy.policyId} className="text-sm">{policy.effectiveFrom} · {money(policy.minimumCost)} · {tr("lebih dari", "over")} {policy.minimumLifeMonths} {tr("bulan", "months")}</p>)}
          <form className="space-y-3 text-xs" onSubmit={(event) => {
            event.preventDefault();
            const form = event.currentTarget;
            const data = new FormData(form);
            submit(async () => {
              await api.createPolicy({
                effectiveFrom: dataValue(data, "date"), minimumCost: dataValue(data, "cost"),
                minimumLifeMonths: Number(dataValue(data, "minimumLife")), reason: dataValue(data, "reason"),
              });
              form.reset();
            });
          }}>
            <label className="block">{tr("Berlaku mulai", "Effective from")}<input className={assetField} name="date" type="date" required /></label>
            <label className="block">{tr("Nilai minimum", "Minimum cost")} ({currency})
              <input className={assetField} name="cost" type="number" min="0.0001" step="0.0001" required />
            </label>
            <label className="block">{tr("Umur minimum (bulan)", "Minimum life (months)")}
              <input className={assetField} name="minimumLife" type="number" min="1" max="1199" step="1" required />
            </label>
            <label className="block">{tr("Dasar kebijakan", "Policy reason")}<input className={assetField} name="reason" maxLength={300} required /></label>
            <button className={assetPrimary} disabled={busy}>{tr("Simpan kebijakan", "Save policy")}</button>
          </form>
        </section>
      </div>
    </details>
  );
}
