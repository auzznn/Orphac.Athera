import fs from "node:fs";
import path from "node:path";
import { expect, test } from "./test-base";
import type { Page } from "@playwright/test";

const repoRoot = path.resolve(__dirname, "../../..");
const evidenceDir = path.join(repoRoot, "docs/evidence/S44/screenshots");
const tenantId = "aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaa01";
const jktId = "aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaa101";
const demoPassword = process.env.ATHERA_DEMO_PASSWORD ?? "AtheraDemo!2026";
const fixturePdf = path.join(repoRoot, "services/assistant/tests/fixtures/customer-po-digital.pdf");

async function signInAs(page: Page, email: string) {
  await page.goto("/login");
  await page.getByLabel(/Email perusahaan|Work email/).fill(email);
  await page.getByLabel(/Kata sandi|Password/).fill(demoPassword);
  await page.getByRole("button", { name: /^(Masuk|Sign in)$/ }).click();
  await expect(page).toHaveURL(/\/$/);
}

async function openPanel(page: Page) {
  const button = page.locator('[data-testid="ask-athera-button"]:visible').first();
  await expect(button).toBeVisible();
  await page.waitForLoadState("networkidle");
  if ((await page.locator("#ask-athera-panel").count()) === 0) {
    await button.click();
  }
  await expect(page.getByLabel(/Pertanyaan Anda|Your question/)).toBeVisible();
}

test.describe("S44 assistant intake", () => {
  test.beforeAll(() => fs.mkdirSync(evidenceDir, { recursive: true }));

  test("attach, review, confirm journey", async ({ page }) => {
    await page.setViewportSize({ width: 1440, height: 900 });
    await signInAs(page, "dewi.lestari@demo.athera.local");
    await page.goto(`/w/${tenantId}/${jktId}/sales-orders`);
    await openPanel(page);

    await page.locator('input[type="file"]').setInputFiles(fixturePdf);
    await expect(page.getByText("customer-po-digital.pdf")).toBeVisible();
    await page.screenshot({ path: path.join(evidenceDir, "s44-attach-chip-1440.png"), fullPage: false });

    await page.getByRole("button", { name: /Kirim pertanyaan|Send question/ }).click();
    await expect(page.locator("#ask-athera-panel").locator("p", { hasText: /Fake model: I read the attached purchase order/ })).toBeVisible({ timeout: 60_000 });
    await expect(page.getByText(/Draf pesanan penjualan|Draft sales order/)).toBeVisible();
    await expect(page.getByText(/3 baris · 1 perlu diperiksa|3 lines · 1 to check/)).toBeVisible();
    await page.screenshot({ path: path.join(evidenceDir, "s44-draft-card-1440.png"), fullPage: false });

    await page.getByRole("button", { name: /Tinjau draf|Review draft/ }).click();
    await expect(page).toHaveURL(/sales-orders\?assistantProposal=/);
    await expect(page.getByText(/Disiapkan oleh Tanya Athera|Prepared by Ask Athera/)).toBeVisible({ timeout: 15_000 });
    await expect(page.locator("#so-ed-cust-ref")).toHaveValue("GRN/PO/2026/1207");
    const sourceLink = page.getByRole("link", { name: /Buka dokumen pelanggan|Open the customer's document/ });
    await expect(sourceLink).toHaveAttribute("href", /\/assistant\/attachments\//);
    await expect(page.getByText(/Dicocokkan berdasarkan deskripsi|Matched by description/)).toBeVisible();
    await page.screenshot({ path: path.join(evidenceDir, "s44-review-form-1440.png"), fullPage: false });

    const sealLine = page.locator("#so-line-item-1").locator("xpath=ancestor::div[contains(@class,'md:grid-cols-12')][1]");
    await sealLine.scrollIntoViewIfNeeded();
    await page.screenshot({ path: path.join(evidenceDir, "s44-review-flagged-line-1440.png"), fullPage: false });

    // mobile view of the review form
    await page.setViewportSize({ width: 390, height: 844 });
    await page.screenshot({ path: path.join(evidenceDir, "s44-review-mobile-390.png"), fullPage: false });
    await page.setViewportSize({ width: 1440, height: 900 });

    const proposalId = new URL(page.url()).searchParams.get("assistantProposal")!;
    await page.locator("#so-save-draft-btn").click();
    await expect(page.getByText("GRN/PO/2026/1207").first()).toBeVisible({ timeout: 20_000 });

    // close the order detail sheet, then reopen panel: card shows saved state
    const closeDetail = page.locator("#so-detail-close");
    if (await closeDetail.isVisible().catch(() => false)) await closeDetail.click();
    await openPanel(page);
    await expect(page.getByText(/Disimpan sebagai|Saved as/)).toBeVisible({ timeout: 15_000 });
    await page.screenshot({ path: path.join(evidenceDir, "s44-saved-card-1440.png"), fullPage: false });

    // dark theme card evidence: re-open a fresh thread is not possible; capture current panel in dark
    await page.evaluate(() => {
      window.localStorage.setItem("athera.theme", "dark");
      document.documentElement.setAttribute("data-theme", "dark");
    });
    await page.reload();
    await openPanel(page);
    await expect(page.getByText(/Disimpan sebagai|Saved as/)).toBeVisible({ timeout: 15_000 });
    await page.screenshot({ path: path.join(evidenceDir, "s44-draft-card-dark-1440.png"), fullPage: false });

    // API verification
    const status = await page.request.get(`/api/workspaces/${tenantId}/entities/${jktId}/assistant/proposals/${proposalId}`);
    expect(status.status()).toBe(200);
    const detail = await status.json();
    expect(detail.status).toBe("CONFIRMED");

    const csrf = ((await (await page.request.get("/api/auth/csrf")).json()) as { requestToken: string }).requestToken;
    const draft = detail.proposed.draft;
    const second = await page.request.post(
      `/api/workspaces/${tenantId}/entities/${jktId}/assistant/proposals/${proposalId}/confirm`,
      {
        headers: { "X-CSRF-Token": csrf, "Content-Type": "application/json" },
        data: {
          customerPartnerId: draft.customerPartnerId,
          currencyCode: "IDR",
          orderDate: "2026-12-05",
          requestedDeliveryDate: draft.requestedDeliveryDate,
          deliveryAddressSnapshot: draft.deliveryAddress,
          paymentTermsDays: draft.paymentTermsDays,
          customerReference: draft.customerReference,
          creditLimitOverrideRequested: false,
          notes: draft.notes,
          lines: draft.lines
            .filter((l: { itemId: string | null }) => l.itemId)
            .map((l: { itemId: string; orderedUomId: string; orderedQuantity: string; unitPrice: string }) => ({
              lineageLineKey: null,
              itemId: l.itemId,
              orderedUomId: l.orderedUomId,
              orderedQuantity: Number(l.orderedQuantity),
              unitPrice: Number(l.unitPrice),
              discountAmount: 0,
              taxCodeId: null,
              requestedDeliveryDate: null,
              lineDescription: null,
            })),
        },
      },
    );
    if (second.status() !== 409) {
      console.log("second confirm status", second.status(), await second.text());
    }
    expect(second.status()).toBe(409);
  });

  test("prohibited user has no attach control and confirm is forbidden", async ({ page }) => {
    await signInAs(page, "rina.utami@demo.athera.local");
    await page.goto(`/w/${tenantId}/${jktId}/sales-orders`);
    await openPanel(page);
    await expect(page.getByLabel(/Pertanyaan Anda|Your question/)).toBeVisible();
    await expect(page.getByRole("button", { name: /Lampirkan pesanan pembelian|Attach a purchase order/ })).toHaveCount(0);

    const csrf = ((await (await page.request.get("/api/auth/csrf")).json()) as { requestToken: string }).requestToken;
    const randomId = crypto.randomUUID();
    const res = await page.request.post(
      `/api/workspaces/${tenantId}/entities/${jktId}/assistant/proposals/${randomId}/confirm`,
      {
        headers: { "X-CSRF-Token": csrf, "Content-Type": "application/json" },
        data: {
          customerPartnerId: "00000000-0000-0000-0000-000000000000",
          currencyCode: "IDR",
          orderDate: "2026-12-05",
          requestedDeliveryDate: null,
          deliveryAddressSnapshot: "x",
          paymentTermsDays: 0,
          customerReference: null,
          creditLimitOverrideRequested: false,
          notes: null,
          lines: [],
        },
      },
    );
    expect(res.status()).toBe(403);
  });
});
