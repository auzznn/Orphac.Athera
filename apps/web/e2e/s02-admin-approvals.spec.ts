import fs from "node:fs";
import path from "node:path";
import { expect, test } from "./test-base";
import type { Page } from "@playwright/test";
import { confirmAndRetry } from "./step-up";
import { signOut } from "./account-actions";

const repoRoot = path.resolve(__dirname, "../../..");
const evidenceDir = path.join(repoRoot, "docs/evidence/S02/screenshots");
const reviewDir = path.join(repoRoot, ".impeccable/review");

const TENANT_NUSA_ID = "aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaa01";
const ENTITY_NUSA_JKT_ID = "aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaa101";

const demoPassword = process.env.ATHERA_DEMO_PASSWORD ?? "AtheraDemo!2026";

async function signInAs(page: Page, email: string) {
  await page.setViewportSize({ width: 1280, height: 800 });
  await page.goto("/login");
  await page.getByLabel(/Email perusahaan|Work email/).fill(email);
  await page.getByLabel(/Kata sandi|Password/).fill(demoPassword);
  await page.getByRole("button", { name: /^(Masuk|Sign in)$/ }).click();
  await expect(page).toHaveURL(/\/$/);
}

test.describe("S02 Organization Administration, Approvals, Audit and Outbox", () => {
  test.beforeAll(() => {
    fs.mkdirSync(evidenceDir, { recursive: true });
    fs.mkdirSync(reviewDir, { recursive: true });
  });

  test("S02-E2E-01 U2 invites U3, U3 accepts token and gains NUSA-JKT, then U2 dispatches outbox and revokes U3", async ({
    page,
  }) => {
    // 1. Admin U2 opens Administration sheet for NUSA-JKT and invites U3
    await signInAs(page, "budi.santoso@demo.athera.local");
    await page.goto(`/w/${TENANT_NUSA_ID}/${ENTITY_NUSA_JKT_ID}/admin`);
    await expect(page.getByRole("heading", { level: 1 })).toHaveText(
      /Administrasi perusahaan, undangan & audit|Company administration, invitations & audit/,
    );

    const desktopClipped = await page.evaluate(() =>
      Array.from(document.querySelectorAll(".overflow-x-auto")).some(
        (el) => el.scrollWidth > el.clientWidth + 1,
      ),
    );
    expect(desktopClipped).toBe(false);

    await page.getByLabel(/Email penerima|Recipient email/).fill("hendra.wijaya@demo.athera.local");
    await confirmAndRetry(page, page.getByRole("button", { name: /Buat undangan|Create invitation/ }), demoPassword);

    const tokenBanner = page.getByTestId("issued-invite-token");
    await expect(tokenBanner).toBeVisible();
    const rawToken = (await tokenBanner.innerText()).trim();
    expect(rawToken.length).toBeGreaterThan(20);

    await page.evaluate(() => window.scrollTo(0, 0));
    await page.screenshot({ path: path.join(evidenceDir, "s02-admin-desktop.png"), fullPage: true });
    await page.setViewportSize({ width: 390, height: 844 });
    const mobileAdminOverflow = await page.evaluate(() => document.documentElement.scrollWidth > window.innerWidth);
    expect(mobileAdminOverflow).toBe(false);
    await page.evaluate(() => window.scrollTo(0, 0));
    await page.screenshot({ path: path.join(evidenceDir, "s02-admin-mobile.png"), fullPage: true });
    await page.setViewportSize({ width: 1280, height: 800 });

    await signOut(page);

    // 2. Unassigned user U3 signs in and redeems invitation token
    await signInAs(page, "hendra.wijaya@demo.athera.local");
    await page.goto(`/invitations?token=${encodeURIComponent(rawToken)}`);
    await confirmAndRetry(page, page.getByRole("button", { name: /Terima undangan & aktifkan akses|Accept invitation & activate scope/ }), demoPassword);
    await expect(page.getByText(/Undangan diterima|Invitation accepted/)).toBeVisible();
    await expect(page.locator('button[aria-controls="scope-switcher-panel-desktop"]')).toContainText(/Pilih perusahaan \(1\)|Select company \(1\)/);
    await expect(page.getByText(/Tanpa Ruang Kerja Aktif|No Active Workspace/)).toHaveCount(0);
    await page.screenshot({ path: path.join(evidenceDir, "s02-invitation-accept-desktop.png"), fullPage: true });

    await page.getByRole("link", { name: /Masuk ke perusahaan sekarang|Open granted company/ }).click();
    await expect(page).toHaveURL(new RegExp(`/w/${TENANT_NUSA_ID}/${ENTITY_NUSA_JKT_ID}$`));
    await expect(page.getByRole("heading", { level: 1 })).toHaveText("PT Nusantara Distribusi Jakarta");
    await signOut(page);

    // 3. Admin U2 returns to NUSA-JKT Admin, dispatches outbox, and revokes U3 cleanly (restoring default-deny state)
    await signInAs(page, "budi.santoso@demo.athera.local");
    await page.goto(`/w/${TENANT_NUSA_ID}/${ENTITY_NUSA_JKT_ID}/admin`);
    const dispatchBtn = page.getByRole("button", { name: /Proses antrean outbox|Process outbox queue/ });
    await Promise.all([
      page.waitForResponse((r) => r.url().includes("/outbox/dispatch") && r.request().method() === "POST"),
      dispatchBtn.click(),
    ]);
    await expect(dispatchBtn).toBeEnabled();
    await page.waitForLoadState("networkidle");

    const hendraRow = page
      .locator("tbody tr", { hasText: "hendra.wijaya@demo.athera.local" })
      .filter({ has: page.getByRole("button", { name: /Cabut akses|Revoke access/ }) });
    await confirmAndRetry(page, hendraRow.getByRole("button", { name: /Cabut akses|Revoke access/ }), demoPassword);
    await expect(
      page.locator("tbody tr", { hasText: "hendra.wijaya@demo.athera.local" }).first(),
    ).toContainText(/Dicabut|Revoked|REVOKED/i);
    await expect(
      page.getByText(/Akses entitas hukum dicabut|Legal entity access revoked/).first(),
    ).toBeVisible();
  });

  test("S02-E2E-02 U1 submits approval request, self-approval blocked in UI, and U2 approves independently", async ({
    page,
  }) => {
    const justification = `E2E Sales Read Request ${Date.now()}`;

    await signInAs(page, "rina.utami@demo.athera.local");
    await page.goto(`/w/${TENANT_NUSA_ID}/${ENTITY_NUSA_JKT_ID}/approvals`);
    await page.getByLabel(/Izin yang diminta|Requested permission/).selectOption("sales.read");
    await page.getByLabel(/Justifikasi operasional|Business justification/).fill(justification);
    await page.getByRole("button", { name: /Kirim permintaan persetujuan|Submit approval request/ }).click();

    const ownRow = page.locator("tr", { hasText: justification });
    await expect(ownRow).toBeVisible();
    await expect(ownRow).toContainText(/Aturan persetujuan independen|Independent approval rule/);
    await expect(ownRow.getByRole("button", { name: /Setujui|Approve/ })).toHaveCount(0);

    await page.screenshot({ path: path.join(evidenceDir, "s02-approvals-requester-desktop.png"), fullPage: true });
    await signOut(page);

    // Distinct authorized approver U2 reviews and approves
    await signInAs(page, "budi.santoso@demo.athera.local");
    await page.goto(`/w/${TENANT_NUSA_ID}/${ENTITY_NUSA_JKT_ID}/approvals`);
    const reviewRow = page.locator("tr", { hasText: justification });
    await expect(reviewRow).toBeVisible();
    await reviewRow.locator("input[type='text']").fill("Approved independently by group controller");
    await page.screenshot({ path: path.join(evidenceDir, "s02-approvals-pending-approver-desktop.png"), fullPage: true });
    await reviewRow.getByRole("button", { name: /Setujui|Approve/ }).click();
    await expect(reviewRow).toContainText(/Disetujui|Approved/);

    const desktopClipped = await page.evaluate(() =>
      Array.from(document.querySelectorAll(".overflow-x-auto")).some(
        (el) => el.scrollWidth > el.clientWidth + 1,
      ),
    );
    expect(desktopClipped).toBe(false);

    await page.screenshot({ path: path.join(evidenceDir, "s02-approvals-desktop.png"), fullPage: true });
    fs.copyFileSync(path.join(evidenceDir, "s02-approvals-desktop.png"), path.join(reviewDir, "desktop.png"));

    await page.setViewportSize({ width: 390, height: 844 });
    const mobileOverflow = await page.evaluate(() => document.documentElement.scrollWidth > window.innerWidth);
    expect(mobileOverflow).toBe(false);
    await page.screenshot({ path: path.join(evidenceDir, "s02-approvals-mobile.png"), fullPage: true });
    fs.copyFileSync(path.join(evidenceDir, "s02-approvals-mobile.png"), path.join(reviewDir, "mobile.png"));
  });
});
