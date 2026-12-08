import path from "node:path";
import { expect, test } from "./test-base";
import type { Page } from "@playwright/test";
import type { components } from "../src/lib/api/schema";

const tenantId = "aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaa01";
const entityId = "aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaa101";
const finance = `/api/workspaces/${tenantId}/entities/${entityId}/finance`;
const pagePath = `/w/${tenantId}/${entityId}/finance`;
const password = process.env.ATHERA_DEMO_PASSWORD ?? "AtheraDemo!2026";
const evidence = path.resolve(__dirname, "../../../docs/evidence/S33");

test.use({ actionTimeout: 15_000 });

async function signIn(page: Page, email: string) {
  await page.goto("/login");
  await page.getByLabel(/Email perusahaan|Work email/).fill(email);
  await page.getByLabel(/Kata sandi|Password/).fill(password);
  await page.getByRole("button", { name: /^(Masuk|Sign in)$/ }).click();
  await expect(page).toHaveURL(/\/$/);
}

async function api<T>(page: Page, url: string, data?: object): Promise<T> {
  return await page.evaluate(async ({ url, data }) => {
    const headers: Record<string, string> = {};
    if (data) {
      const auth = await (await fetch("/api/auth/csrf", { cache: "no-store" })).json();
      headers["X-CSRF-Token"] = auth.requestToken;
      headers["Content-Type"] = "application/json";
    }
    const response = await fetch(url, { method: data ? "POST" : "GET", body: data ? JSON.stringify(data) : undefined, headers });
    if (!response.ok) throw new Error(`${url} returned ${response.status} ${await response.text()}`);
    return response.json();
  }, { url, data }) as T;
}

async function openRegister(page: Page) {
  await page.goto(pagePath);
  await page.getByRole("tab", { name: /^Aset Tetap$|^Fixed Assets$/ }).click();
  await expect(page.getByRole("heading", { name: /Daftar aset tetap|Fixed asset record/ })).toBeVisible();
}

test("S33 posts an independently approved acquisition and monthly depreciation", async ({ page, browser }) => {
  test.setTimeout(120_000);
  await page.setViewportSize({ width: 1280, height: 800 });
  const stamp = String(Date.now()).slice(-7);
  const code = `FA-${stamp}`;
  const assetName = "Packaging bench";
  const acquisition = `Equipment acquisition ${stamp}`;
  const ready = "2026-11-12";
  const close = "2026-11-30";
  const reviewContext = await browser.newContext({ viewport: { width: 1280, height: 800 } });
  try {
    const reviewer = await reviewContext.newPage();
    await signIn(reviewer, "budi.santoso@demo.athera.local");
    await api(reviewer, "/api/auth/step-up", { method: "password", password, credential: null, code: null });
    const existing = await api<{ items: components["schemas"]["GlAccountDto"][] }>(reviewer, `${finance}/accounts`);
    const expense = existing.items.find((account) => account.accountCode === "5300")!;
    const capital = existing.items.find((account) => account.accountCode === "3100")!;
    const revenue = existing.items.find((account) => account.accountCode === "4100")!;
    const create = (tag: string, name: string, category: string) => api<components["schemas"]["GlAccountDto"]>(
      reviewer, `${finance}/accounts`, { accountCode: `${tag}-${stamp}`, name, accountType: "ASSET", accountCategory: category,
        parentAccountId: null, allowPosting: true, isControlAccount: category.startsWith("FIXED_ASSET") });
    const cost = await create("1500", "Asset cost", "FIXED_ASSET_CONTROL");
    const depreciation = await create("1590", "Accumulated depreciation", "FIXED_ASSET_CONTRA");
    const impairment = await create("1591", "Accumulated impairment", "FIXED_ASSET_CONTRA");
    const clearing = await create("1515", "Asset disposal clearing", "GENERAL");
    const assetClass = await api<components["schemas"]["FixedAssetClass"]>(reviewer, `${finance}/fixed-assets/classes`, {
      code: `EQUIP-${stamp}`, name: "Equipment", defaultLifeMonths: 24, costAccountId: cost.accountId,
      accumulatedDepreciationAccountId: depreciation.accountId, accumulatedImpairmentAccountId: impairment.accountId,
      depreciationExpenseAccountId: expense.accountId, impairmentExpenseAccountId: expense.accountId,
      disposalClearingAccountId: clearing.accountId, disposalGainAccountId: revenue.accountId, disposalLossAccountId: expense.accountId,
    });

    await signIn(page, "siti.rahayu@demo.athera.local");
    const source = await api<components["schemas"]["JournalRequestDetailDto"]>(page, `${finance}/journal-requests`, {
      reference: `S33-${stamp}`, postingDate: ready, currencyCode: "IDR", description: acquisition, autoReverseOn: null,
      lines: [{ accountId: expense.accountId, description: acquisition, debitAmount: 12_000_000, creditAmount: 0 },
        { accountId: capital.accountId, description: "Owner-funded acquisition", debitAmount: 0, creditAmount: 12_000_000 }],
    });
    await api(reviewer, `${finance}/journal-requests/${source.journalRequestId}/decision`, { decision: "APPROVED", reason: null });
    await openRegister(page);

    await page.getByRole("button", { name: /Siapkan kapitalisasi|Prepare capitalization/ }).click();
    await page.getByLabel(/Cari jurnal atau tagihan|Find journal or bill/).fill(acquisition);
    await page.getByRole("button", { name: /Cari sumber|Find source/ }).click();
    const selectedSource = page.getByRole("option").filter({ hasText: acquisition });
    await expect(selectedSource).toHaveCount(1);
    await page.getByLabel(/Baris debit sumber|Source debit line/).selectOption((await selectedSource.getAttribute("value"))!);
    await page.getByLabel(/^Kode aset$|^Asset code$/).fill(code);
    await page.getByLabel(/^Nama aset$|^Asset name$/).fill(assetName);
    await page.getByLabel(/Kelas aset|Asset class/).selectOption(assetClass.classId);
    await page.getByLabel(/Tanggal siap pakai|Ready-for-use date/).fill(ready);
    await page.getByLabel(/^Tanggal pembukuan$|^Posting date$/).fill(ready);
    await page.getByLabel(/Dasar kapitalisasi|Capitalization evidence/).fill("Approved purchase and ready-for-use evidence");
    await page.getByRole("button", { name: /Simpan pengajuan|Save request/ }).click();
    await expect(page.getByRole("row", { name: new RegExp(code) })).toContainText(/Menunggu persetujuan|Awaiting approval/);

    await openRegister(reviewer);
    await reviewer.getByRole("button", { name: new RegExp(code) }).click();
    await reviewer.getByRole("button", { name: /Setujui kapitalisasi|Approve capitalization/ }).click();
    await reviewer.getByRole("button", { name: /^Bukukan$|^Post transaction$/ }).click();
    await expect(reviewer.getByRole("row", { name: new RegExp(code) })).toContainText(/Dibukukan|Posted/);

    await page.getByRole("button", { name: /Siapkan penyusutan|Prepare depreciation/ }).click();
    await page.getByLabel(/^Tanggal pembukuan$|^Posting date$/).fill(close);
    await page.getByLabel(/Alasan dan bukti|Reason and evidence/).fill("November depreciation close");
    await page.getByRole("button", { name: /Simpan pengajuan|Save request/ }).click();
    await expect(page.getByText("November depreciation close")).toBeVisible();

    await openRegister(reviewer);
    await reviewer.getByRole("button", { name: /Setujui pembukuan|Approve posting/ }).click();
    await reviewer.getByRole("button", { name: /^Bukukan$|^Post transaction$/ }).click();
    const row = reviewer.getByRole("row", { name: new RegExp(code) });
    await expect(row).toContainText(/11[.,]500[.,]000/);
    await row.getByRole("button").click();
    await expect(reviewer.getByRole("list", { name: /Riwayat aset|Asset history/ })).toContainText("November depreciation close");
    const detail = reviewer.getByRole("region", { name: new RegExp(code) });
    await expect(detail).toContainText("November 2026");
    await expect(detail).toContainText(/11[.,]500[.,]000/);
    await reviewer.evaluate(() => window.scrollTo(0, 0));
    await reviewer.screenshot({ fullPage: true, path: path.join(evidence, "register-desktop.png") });
    await reviewer.setViewportSize({ width: 390, height: 844 });
    expect(await reviewer.evaluate(() => document.documentElement.scrollWidth > window.innerWidth)).toBe(false);
    await reviewer.screenshot({ fullPage: true, path: path.join(evidence, "register-mobile.png") });
  } finally {
    await reviewContext.close();
  }
});
