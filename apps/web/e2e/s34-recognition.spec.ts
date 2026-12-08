import path from "node:path";
import { expect, test } from "./test-base";
import type { Page } from "@playwright/test";
import type { components } from "../src/lib/api/schema";

const tenant = "aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaa01";
const entity = "aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaa101";
const finance = `/api/workspaces/${tenant}/entities/${entity}/finance`;
const recognitionPage = `/w/${tenant}/${entity}/finance?tab=recognition`;
const password = process.env.ATHERA_DEMO_PASSWORD ?? "AtheraDemo!2026";
const evidence = path.resolve(__dirname, "../../../docs/evidence/S34");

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
      const csrf = await (await fetch("/api/auth/csrf", { cache: "no-store" })).json();
      headers["X-CSRF-Token"] = csrf.requestToken;
      headers["Content-Type"] = "application/json";
    }
    const response = await fetch(url, { method: data ? "POST" : "GET", body: data ? JSON.stringify(data) : undefined, headers });
    if (!response.ok) throw new Error(`${url} returned ${response.status} ${await response.text()}`);
    return response.json();
  }, { url, data }) as T;
}

async function approve(page: Page, evidenceText: string) {
  await page.goto(recognitionPage);
  const request = page.getByRole("listitem").filter({ hasText: evidenceText });
  await request.getByRole("button", { name: /Tinjau dan setujui|Review and approve/ }).click();
  await page.getByRole("button", { name: /^Bukukan$|^Post recognition$/ }).click();
  await expect(request).toContainText(/Dibukukan|Posted/);
}

test("S34 defers a posted service source and releases the earned portion", async ({ page, browser }) => {
  test.setTimeout(110_000);
  const reviewerContext = await browser.newContext({ viewport: { width: 1280, height: 800 } });
  try {
    const reviewer = await reviewerContext.newPage();
    await signIn(reviewer, "budi.santoso@demo.athera.local");
    await api(reviewer, "/api/auth/step-up", { method: "password", password, credential: null, code: null });
    await signIn(page, "siti.rahayu@demo.athera.local");
    const accounts = await api<{ items: components["schemas"]["GlAccountDto"][] }>(reviewer, finance + "/accounts");
    const sourceOffset = await api<components["schemas"]["GlAccountDto"]>(reviewer, finance + "/accounts", {
      accountCode: "1198", name: "S34 settlement in transit", accountType: "ASSET", accountCategory: "GENERAL",
      parentAccountId: null, allowPosting: true, isControlAccount: false,
    });
    const revenue = accounts.items.find((account) => account.accountCode === "4100")!;
    const label = `Advance service agreement ${String(Date.now()).slice(-7)}`;
    const source = await api<components["schemas"]["JournalRequestDetailDto"]>(page, finance + "/journal-requests",
      { reference: label, postingDate: "2026-11-12", currencyCode: "IDR", description: label, autoReverseOn: null,
        lines: [{ accountId: sourceOffset.accountId, description: "Customer settlement in transit", debitAmount: 300_000, creditAmount: 0 },
          { accountId: revenue.accountId, description: label, debitAmount: 0, creditAmount: 300_000 }] });
    await api(reviewer, `${finance}/journal-requests/${source.journalRequestId}/decision`, { decision: "APPROVED", reason: null });

    await page.goto(recognitionPage);
    await expect(page.getByRole("heading", { name: /Pengakuan pendapatan dan beban|Revenue and expense recognition/ })).toBeVisible();
    await page.getByRole("button", { name: /Siapkan jadwal|Prepare schedule/ }).click();
    await page.getByLabel(/Cari jurnal sumber|Find source journal/).fill(label);
    await page.getByRole("button", { name: /^Cari$|^Search$/ }).click();
    const option = page.getByRole("option").filter({ hasText: label });
    await expect(option).toHaveCount(1);
    await page.getByLabel(/Baris jurnal sumber|Source journal line/).selectOption((await option.getAttribute("value"))!);
    await page.getByLabel(/Awal masa manfaat|Service starts/).fill("2026-11-21");
    await page.getByLabel(/Akhir masa manfaat|Service ends/).fill("2026-12-20");
    await page.getByLabel(/Tanggal pembukuan|Posting date/).fill("2026-11-12");
    await page.getByLabel(/Dasar dan bukti|Reason and evidence/).fill(label);
    await page.getByRole("button", { name: /Simpan pengajuan|Save request/ }).click();
    await expect(page.getByText(label, { exact: true })).toBeVisible();
    await approve(reviewer, label);

    const periodEvidence = `November service recognition ${label.slice(-7)}`;
    await page.getByRole("button", { name: /Siapkan akhir periode|Prepare period run/ }).click();
    await page.getByLabel(/Periode pembukuan|Accounting period/).selectOption({ label: "2026-11" });
    await page.getByRole("button", { name: /Pratinjau pengakuan|Preview recognition/ }).click();
    await expect(page.getByText(/1 jadwal|1 schedules/)).toContainText(/100[.,]000/);
    await page.getByLabel(/Dasar dan bukti|Reason and evidence/).fill(periodEvidence);
    await page.getByRole("button", { name: /Simpan pengajuan|Save request/ }).click();
    await expect(page.getByText(periodEvidence, { exact: true })).toBeVisible();
    await approve(reviewer, periodEvidence);

    const schedule = reviewer.getByRole("listitem").filter({ hasText: label });
    await expect(schedule).toContainText(/(?:Diakui|Recognized).*100[.,]000/);
    await reviewer.evaluate(() => window.scrollTo(0, 0));
    await reviewer.screenshot({ path: path.join(evidence, "recognition-desktop.png"), fullPage: true });
    await reviewer.setViewportSize({ width: 390, height: 844 });
    expect(await reviewer.evaluate(() => document.documentElement.scrollWidth > window.innerWidth)).toBe(false);
    await reviewer.screenshot({ path: path.join(evidence, "recognition-mobile.png"), fullPage: true });
  } finally {
    await reviewerContext.close();
  }
});
