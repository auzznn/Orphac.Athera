import fs from "node:fs";
import path from "node:path";
import { expect, test } from "./test-base";
import type { Page } from "@playwright/test";
import { signOut } from "./account-actions";

const repoRoot = path.resolve(__dirname, "../../..");
const evidenceDir = path.join(repoRoot, "docs/evidence/S19/screenshots");
const reviewDir = path.join(repoRoot, ".impeccable/review");

const TENANT_NUSA_ID = "aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaa01";
const ENTITY_NUSA_JKT_ID = "aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaa101";
const ENTITY_NUSA_SBY_ID = "aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaa102";
const TENANT_SMDR_ID = "bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbb01";
const ENTITY_SMDR_BDG_ID = "bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbb101";

const demoPassword = process.env.ATHERA_DEMO_PASSWORD ?? "AtheraDemo!2026";

async function signInAs(page: Page, email: string) {
  await page.setViewportSize({ width: 1280, height: 800 });
  await page.goto("/login");
  await page.getByLabel(/Email perusahaan|Work email/).fill(email);
  await page.getByLabel(/Kata sandi|Password/).fill(demoPassword);
  await page.getByRole("button", { name: /^(Masuk|Sign in)$/ }).click();
  await expect(page).toHaveURL(/\/$/);
}

async function completeStepUp(page: Page) {
  await expect(page.getByRole("dialog")).toContainText(/Verifikasi ulang diperlukan|Re-authentication required/);
  await page.locator("#step-up-password").fill(demoPassword);
  await page.getByRole("button", { name: /^Verifikasi$|^Verify$/ }).click();
  await expect(page.getByRole("dialog")).toContainText(/Verifikasi berhasil|Verification succeeded|fresh verification/i);
  await page.getByRole("button", { name: /Tutup|Close/ }).click();
}

test.describe("S04 Financial Configuration and Immutable Posting Kernel", () => {
  test.beforeAll(() => {
    fs.mkdirSync(evidenceDir, { recursive: true });
    fs.mkdirSync(reviewDir, { recursive: true });
  });

  test("S19-E2E-01 preparer submits, approver approves with step-up, reversal follows the same four-eyes flow", async ({
    page,
  }) => {
    test.setTimeout(90_000);
    const stamp = String(Date.now()).slice(-6);
    const reference = `E2E-S19-${stamp}`;
    const memoText = `Biaya Kirim Jakarta ${stamp}`;
    const reversalReason = `Koreksi E2E S19 ${stamp}`;

    await signInAs(page, "siti.rahayu@demo.athera.local");
    await page.goto(`/w/${TENANT_NUSA_ID}/${ENTITY_NUSA_JKT_ID}/finance`);
    await expect(page.getByRole("heading", { level: 1 })).toHaveText(
      /Konfigurasi keuangan & jurnal buku besar|Financial configuration & general ledger/,
    );

    await page.locator("#journal-date").fill("2026-11-18");
    await page.locator("#journal-source-key").fill(reference);
    await page.locator("#journal-memo").fill(memoText);
    await page.locator("#draft-acc-0").selectOption({ label: "5300 — Beban Operasional Umum" });
    await page.locator("#draft-acc-1").selectOption({ label: "3100 — Modal Disetor" });
    await page.locator("#draft-debit-0").fill("250000");
    await page.locator("#draft-credit-1").fill("250000");
    await page.screenshot({ path: path.join(evidenceDir, "s19-journal-composer-desktop.png"), fullPage: true });
    await page.getByRole("button", { name: /Ajukan jurnal|Submit journal for approval/ }).click();

    await expect(page.getByText(/Orang lain yang memiliki izin persetujuan|Another person with approval permission/)).toBeVisible();
    await expect(page.getByText(/Rincian permintaan jurnal|Journal request detail/)).toBeVisible();
    await expect(page.locator("main")).toContainText(/Menunggu|Pending/);
    await page.screenshot({ path: path.join(evidenceDir, "s19-pending-request-desktop.png"), fullPage: true });

    await page.setViewportSize({ width: 390, height: 844 });
    const mobileOverflow = await page.evaluate(() => document.documentElement.scrollWidth > window.innerWidth);
    expect(mobileOverflow).toBe(false);
    await page.screenshot({ path: path.join(evidenceDir, "s19-request-list-mobile.png"), fullPage: true });
    await page.setViewportSize({ width: 1280, height: 800 });

    await signOut(page);
    await signInAs(page, "budi.santoso@demo.athera.local");
    await page.goto(`/w/${TENANT_NUSA_ID}/${ENTITY_NUSA_JKT_ID}/finance`);
    await page.getByText(reference).click();
    await expect(page.getByText(/Rincian permintaan jurnal|Journal request detail/)).toBeVisible();
    await expect(page.getByRole("button", { name: /Setujui|Approve/ })).toBeVisible();
    await page.screenshot({ path: path.join(evidenceDir, "s19-approver-view-desktop.png"), fullPage: true });

    await page.getByRole("button", { name: /Setujui|Approve/ }).click();
    await completeStepUp(page);
    await page.getByRole("button", { name: /Setujui|Approve/ }).click();
    const postedJournalLink = page.getByRole("button", { name: /Jurnal terposting|Posted journal/ });
    await expect(postedJournalLink).toBeVisible({ timeout: 30_000 });
    await expect(page.locator("main")).toContainText(/Disetujui|Approved/);
    await page.screenshot({ path: path.join(evidenceDir, "s19-approved-request-desktop.png"), fullPage: true });

    const journalNumber = /JRN-2026-11-\d{5}/.exec(await postedJournalLink.innerText())?.[0];
    expect(journalNumber).toBeTruthy();

    await signOut(page);
    await signInAs(page, "siti.rahayu@demo.athera.local");
    await page.goto(`/w/${TENANT_NUSA_ID}/${ENTITY_NUSA_JKT_ID}/finance`);
    await page.getByRole("button", { name: new RegExp(`\\(${journalNumber}\\)`) }).click();
    await page.locator("#reversal-date").fill("2026-11-18");
    await page.locator("#reversal-reason").fill(reversalReason);
    await page.getByRole("button", { name: /Ajukan pembalikan|Request reversal/ }).click();
    await expect(page.getByText(/Permintaan pembalikan tersimpan|reversal request is PENDING/i)).toBeVisible();
    await page.screenshot({ path: path.join(evidenceDir, "s19-reversal-request-desktop.png"), fullPage: true });

    await signOut(page);
    await signInAs(page, "budi.santoso@demo.athera.local");
    await page.goto(`/w/${TENANT_NUSA_ID}/${ENTITY_NUSA_JKT_ID}/finance`);
    await page.getByText(`REV-${journalNumber}`).click();
    await expect(page.getByRole("button", { name: /Setujui|Approve/ })).toBeVisible();
    await page.getByRole("button", { name: /Setujui|Approve/ }).click();
    await completeStepUp(page);
    await page.getByRole("button", { name: /Setujui|Approve/ }).click();
    await expect(page.getByRole("row", { name: new RegExp(`^${journalNumber}`) }).last()).toContainText(/Telah dibalik|Reversed/, { timeout: 20_000 });

    await page.getByRole("tab", { name: /Bagan akun & pemetaan|Chart of accounts & mappings/ }).click();
    await expect(page.locator("#panel-coa")).toContainText("1000");
    await page.getByRole("tab", { name: /Periode fiskal & pajak|Periods & tax rules/ }).click();
    const dppOptionVal = await page
      .locator("#tax-preview-code option", { hasText: "PPN-12-DPP1112" })
      .getAttribute("value");
    expect(dppOptionVal).toBeTruthy();
    await page.locator("#tax-preview-code").selectOption(dppOptionVal!);
    await page.locator("#tax-preview-amount").fill("1000000");
    await page.getByRole("button", { name: /Hitung dasar & pajak|Evaluate tax & base/ }).click();
    await expect(page.getByTestId("tax-preview-result")).toContainText("916.667");
    await expect(page.getByTestId("tax-preview-result")).toContainText("110.000");
  });

  test("S04-E2E-02 U2 on NUSA-SBY sees read-only GL, U1 gets 403 on NUSA-JKT finance and 404 on SMDR", async ({
    page,
  }) => {
    await signInAs(page, "budi.santoso@demo.athera.local");

    await page.goto(`/w/${TENANT_NUSA_ID}/${ENTITY_NUSA_SBY_ID}/finance`);
    await expect(page.getByText(/Mode baca saja|Read-only mode/)).toBeVisible();
    await expect(page.getByRole("button", { name: /Ajukan jurnal|Submit journal for approval/ })).toHaveCount(0);
    await expect(page.getByRole("button", { name: /Ajukan pembalikan|Request reversal/ })).toHaveCount(0);
    const readOnlyRow = page.locator("tbody tr", { hasText: "JRN-2026-11-00001" });
    await expect(readOnlyRow).toBeVisible();
    const viewOnlyBtn = readOnlyRow.getByRole("button", { name: /Lihat baris & sumber|View lines & source/ });
    await expect(viewOnlyBtn).toBeVisible();
    await viewOnlyBtn.click();
    await expect(page.getByText(/Hash payload|Payload hash/)).toBeVisible();
    await page.evaluate(() => window.scrollTo(0, 0));
    await page.screenshot({ path: path.join(evidenceDir, "s04-finance-readonly-desktop.png"), fullPage: true });

    await signOut(page);

    await signInAs(page, "rina.utami@demo.athera.local");
    await page.goto(`/w/${TENANT_NUSA_ID}/${ENTITY_NUSA_JKT_ID}/finance`);
    await expect(page.locator("main").getByRole("alert")).toContainText(/Izin perusahaan tidak mencukupi|Insufficient/);

    await page.goto(`/w/${TENANT_SMDR_ID}/${ENTITY_SMDR_BDG_ID}/finance`);
    await expect(page.locator("main").getByRole("alert")).toContainText(
      /Ruang kerja tidak tersedia|Workspace scope unavailable/,
    );
    const body = await page.locator("main").innerText();
    expect(body).not.toContain("SMDR");
    expect(body).not.toContain("Samudra");
  });
});
