import path from "node:path";
import { expect, test } from "./test-base";
import type { Page } from "@playwright/test";
import { confirmAndRetry } from "./step-up";

const workspace = "/w/aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaa01/aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaa101";
const entity = workspace.replace("/w/", "/api/workspaces/").replace(/\/([^/]+)$/, "/entities/$1");
const payments = `${entity}/payments`;
const password = process.env.ATHERA_DEMO_PASSWORD ?? "AtheraDemo!2026";
const evidence = path.resolve(__dirname, "../../../docs/evidence/S40");

async function signIn(page: Page, email: string) {
  await page.goto("/login");
  await page.getByLabel(/Email perusahaan|Work email/).fill(email);
  await page.getByLabel(/Kata sandi|Password/).fill(password);
  await page.getByRole("button", { name: /^(Masuk|Sign in)$/ }).click();
  await expect(page).toHaveURL(/\/$/);
}

async function post<T>(page: Page, url: string, data: object): Promise<T> {
  return page.evaluate(async ({ url, data }) => {
    const { requestToken } = await (await fetch("/api/auth/csrf", { cache: "no-store" })).json();
    const response = await fetch(url, { method: "POST", headers: { "X-CSRF-Token": requestToken, "Content-Type": "application/json" },
      body: JSON.stringify(data) });
    if (!response.ok) throw new Error(`${url} returned ${response.status}: ${await response.text()}`);
    return response.json();
  }, { url, data });
}

test("S40 posts independently approved bank interest and freezes the reconciled statement", async ({ page, browser }) => {
  test.setTimeout(60_000);
  await page.setViewportSize({ width: 1440, height: 900 });
  await signIn(page, "budi.santoso@demo.athera.local");
  await post(page, "/api/auth/step-up", { method: "password", password });
  const gl = await post<{ accountId: string }>(page, `${entity}/finance/accounts`, {
    accountCode: "1118", name: "S40 reconciliation bank", accountType: "ASSET", accountCategory: "CASH_BANK",
    parentAccountId: null, allowPosting: true, isControlAccount: true,
  });
  const income = await post<{ accountId: string }>(page, `${entity}/finance/accounts`, {
    accountCode: "4198", name: "S40 bank interest income", accountType: "REVENUE", accountCategory: "SALES_REVENUE",
    parentAccountId: null, allowPosting: true, isControlAccount: false,
  });
  const bank = await post<{ bankAccountId: string }>(page, `${payments}/bank-accounts`, {
    accountCode: "S40-BANK", bankName: "S40 sample bank", branchName: null, accountNumber: "400001",
    accountHolderName: "PT Nusantara Distribusi Jakarta", glAccountId: gl.accountId, clearingGlAccountId: null,
    status: "ACTIVE", currencyCode: "IDR",
  });
  await post(page, `${payments}/bank-accounts/${bank.bankAccountId}/matching-rules`, {
    rules: [{ direction: "CREDIT", action: "BANK_INTEREST", descriptionContains: "S40 interest" }],
  });
  const statement = await post<{ statementNumber: string }>(page, `${payments}/bank-statements`, {
    bankAccountId: bank.bankAccountId, statementReference: "S40-INTEREST", statementDate: "2026-12-17",
    openingBalance: 0, closingBalance: 25,
    csvContent: "Date,Direction,Amount,BankReference,Counterparty,Description\n2026-12-17,CREDIT,25,S40-INT,,S40 interest",
  });
  const checker = await browser.newPage({ viewport: { width: 390, height: 844 } });
  async function openReconciliation(view: Page) {
    await view.goto(`${workspace}/payments`);
    await view.locator("#pay-tab-reconciliation").click();
  }
  const row = (view: Page) => view.locator("#pay-statement-lines-table tr").filter({ hasText: "S40-INT" });
  const entry = /^(Charge \/ interest|Biaya \/ bunga)$/;
  try {
    await signIn(checker, "siti.rahayu@demo.athera.local");
    await checker.goto(`${workspace}/payments`);
    await checker.locator("#pay-tab-accounts").click();
    const account = checker.locator("#pay-panel-accounts .divide-y > div").filter({ hasText: "S40-BANK" });
    await account.getByRole("button", { name: /Matching rules|Aturan pencocokan/ }).click();
    await account.getByLabel(/Decision reason|Alasan keputusan/).fill("Verified rule");
    await confirmAndRetry(checker, account.getByRole("button", { name: /Approve revision|Setujui revisi/ }), password);
    await expect(account.getByText(/Active revision 1|Versi aktif 1|Revisi aktif 1/i)).toBeVisible();

    await openReconciliation(page);
    await row(page).getByRole("button", { name: entry }).click();
    await row(page).getByLabel(/Offset account|Akun lawan/).selectOption(income.accountId);
    await row(page).getByRole("button", { name: /Propose entry|Usulkan entri/ }).click();
    await expect(row(page)).toContainText(/Pending approval|Menunggu persetujuan/);
    await expect(row(page).getByRole("button", { name: /Approve and post|Setujui dan posting/ })).toHaveCount(0);
    await row(page).screenshot({ path: path.join(evidence, "bank-entry-pending-desktop.png") });

    await openReconciliation(checker);
    await row(checker).getByRole("button", { name: entry }).click();
    await row(checker).getByLabel(/Decision reason|Alasan keputusan/).fill("Compared bank interest to the original statement");
    await row(checker).getByRole("button", { name: /Approve and post|Setujui dan posting/ }).click();
    await expect(row(checker)).toContainText(/Approved|Disetujui/);
    const close = checker.locator("article").filter({ hasText: statement.statementNumber });
    await close.getByLabel(/Reconciliation reason|Alasan rekonsiliasi/).fill("Statement and posted bank ledger agree");
    await close.getByRole("button", { name: /Reconcile and freeze|Rekonsiliasi dan bekukan/ }).click();
    await expect(close).toContainText(/Reconciled and frozen|Direkonsiliasi dan dibekukan/);
    await expect(close).toContainText("IDR 25.0000");
    expect(await checker.evaluate(() => document.documentElement.scrollWidth)).toBeLessThanOrEqual(390);
    await close.scrollIntoViewIfNeeded();
    await checker.screenshot({ path: path.join(evidence, "bank-statement-frozen-mobile.png") });
  } finally {
    await checker.close();
  }
});
