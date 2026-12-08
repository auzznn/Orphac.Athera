import path from "node:path";
import { expect, test } from "./test-base";
import type { Page } from "@playwright/test";

const workspace = "/w/aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaa01/aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaa101";
const api = workspace.replace("/w/", "/api/workspaces/").replace(/\/([^/]+)$/, "/entities/$1");
const password = process.env.ATHERA_DEMO_PASSWORD ?? "AtheraDemo!2026";
const evidence = path.resolve(__dirname, "../../../docs/evidence/S42");

async function post<T>(page: Page, url: string, body: object): Promise<T> {
  return page.evaluate(async ({ url, body }) => {
    const { requestToken } = await (await fetch("/api/auth/csrf", { cache: "no-store" })).json();
    const response = await fetch(url, {
      method: "POST",
      headers: { "X-CSRF-Token": requestToken, "Content-Type": "application/json" },
      body: JSON.stringify(body),
    });
    if (!response.ok) throw new Error(`${url} returned ${response.status}: ${await response.text()}`);
    return response.json();
  }, { url, body });
}

async function signIn(page: Page, email: string) {
  await page.goto("/login");
  await page.getByLabel(/Email perusahaan|Work email/).fill(email);
  await page.getByLabel(/Kata sandi|Password/).fill(password);
  await page.getByRole("button", { name: /^(Masuk|Sign in)$/ }).click();
  await expect(page).toHaveURL(/\/$/);
  await post(page, "/api/auth/step-up", { method: "password", password });
}

test("S42 locks the tax calendar and independently freezes a bank statement", async ({ page, browser }) => {
  test.setTimeout(90_000);
  const checker = await browser.newPage({ viewport: { width: 1440, height: 900 } });
  try {
    await signIn(page, "budi.santoso@demo.athera.local");
    await signIn(checker, "siti.rahayu@demo.athera.local");
    const tax = `${api}/finance/tax-periods`;
    const draft = await post<{ taxPeriodId: string; version: number }>(page, tax, {
      code: "S42-TAX", startDate: "2026-12-16", endDate: "2026-12-16", note: "Synthetic close calendar",
    });
    const taxPeriod = `${tax}/${draft.taxPeriodId}`;
    await post(checker, `${taxPeriod}/decision`, { approve: true, version: draft.version, note: "Reviewed calendar" });
    const lock = await post<{ version: number }>(page, `${taxPeriod}/request`, { status: "LOCKED", note: "Close tax independently" });
    await post(checker, `${taxPeriod}/decision`, { approve: true, version: lock.version, note: "Reviewed lock" });
    await checker.goto(`${workspace}/finance`);
    await checker.getByRole("tab", { name: /Fiscal Periods & Tax|Periode fiskal & pajak/i }).click();
    const taxRow = checker.getByRole("region", { name: /Tax periods|Periode pajak/ }).getByRole("listitem").filter({ hasText: "S42-TAX" });
    await expect(taxRow).toContainText(/Locked|Terkunci/);
    await taxRow.scrollIntoViewIfNeeded();
    await checker.screenshot({ path: path.join(evidence, "tax-lock-desktop.png") });

    const bankGl = await post<{ accountId: string }>(page, `${api}/finance/accounts`, {
      accountCode: "1119", name: "S42 reconciliation bank", accountType: "ASSET", accountCategory: "CASH_BANK",
      parentAccountId: null, allowPosting: true, isControlAccount: true,
    });
    const income = await post<{ accountId: string }>(page, `${api}/finance/accounts`, {
      accountCode: "4199", name: "S42 interest income", accountType: "REVENUE", accountCategory: "SALES_REVENUE",
      parentAccountId: null, allowPosting: true, isControlAccount: false,
    });
    const payments = `${api}/payments`;
    const bank = await post<{ bankAccountId: string }>(page, `${payments}/bank-accounts`, {
      accountCode: "S42-BANK", bankName: "S42 sample bank", branchName: null, accountNumber: "420001",
      accountHolderName: "Synthetic entity", glAccountId: bankGl.accountId, clearingGlAccountId: null,
      status: "ACTIVE", currencyCode: "IDR",
    });
    const rules = `${payments}/bank-accounts/${bank.bankAccountId}/matching-rules`;
    const rule = await post<{ ruleSetId: string }>(page, rules, {
      rules: [{ direction: "CREDIT", action: "BANK_INTEREST", descriptionContains: "S42 interest" }],
    });
    await post(checker, `${rules}/${rule.ruleSetId}/decision`, { approve: true, reason: "Compared to source statement" });
    const statement = await post<{ statementNumber: string }>(page, `${payments}/bank-statements`, {
      bankAccountId: bank.bankAccountId, statementReference: "S42-INT", statementDate: "2026-12-16",
      openingBalance: 0, closingBalance: 7.0101,
      csvContent: "Date,Direction,Amount,BankReference,Counterparty,Description\n2026-12-16,CREDIT,7.0101,S42-INT,,S42 interest",
    });
    const openReconciliation = async (view: Page) => {
      await view.goto(`${workspace}/payments`);
      await view.locator("#pay-tab-reconciliation").click();
      return view.locator("#pay-statement-lines-table tr").filter({ hasText: "S42-INT" });
    };
    const entry = /^(Charge \/ interest|Biaya \/ bunga)$/;
    const pending = await openReconciliation(page);
    await pending.getByRole("button", { name: entry }).click();
    await pending.getByLabel(/Offset account|Akun lawan/).selectOption(income.accountId);
    await pending.getByRole("button", { name: /Propose entry|Usulkan entri/ }).click();
    await expect(pending).toContainText(/Pending approval|Menunggu persetujuan/);
    await checker.setViewportSize({ width: 390, height: 844 });
    const row = await openReconciliation(checker);
    await row.getByRole("button", { name: entry }).click();
    await row.getByLabel(/Decision reason|Alasan keputusan/).fill("Reviewed interest evidence");
    await row.getByRole("button", { name: /Approve and post|Setujui dan posting/ }).click();
    await expect(row).toContainText(/Approved|Disetujui/);
    const close = checker.locator("article").filter({ hasText: statement.statementNumber });
    await close.getByLabel(/Reconciliation reason|Alasan rekonsiliasi/).fill("Confirmed against ledger");
    await close.getByRole("button", { name: /Reconcile and freeze|Rekonsiliasi dan bekukan/ }).click();
    await expect(close).toContainText(/Reconciled and frozen|Direkonsiliasi dan dibekukan/);
    await expect(close).toContainText("IDR 7.0101");
    expect(await checker.evaluate(() => document.documentElement.scrollWidth)).toBeLessThanOrEqual(390);
    await close.scrollIntoViewIfNeeded();
    await checker.screenshot({ path: path.join(evidence, "bank-freeze-390px.png") });
  } finally {
    await checker.close();
  }
});
