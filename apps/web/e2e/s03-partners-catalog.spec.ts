import fs from "node:fs";
import path from "node:path";
import { expect, test } from "./test-base";
import type { Page } from "@playwright/test";
import { signOut } from "./account-actions";

const repoRoot = path.resolve(__dirname, "../../..");
const evidenceDir = path.join(repoRoot, "docs/evidence/S03/screenshots");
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

test.describe("S03 Partners, Catalogue and Unit of Measure", () => {
  test.beforeAll(() => {
    fs.mkdirSync(evidenceDir, { recursive: true });
    fs.mkdirSync(reviewDir, { recursive: true });
  });

  test("S03-E2E-01 U1 creates dual partner & stock item with exact unit 3 BOX = 72 PCS and NUSA-JKT eligibility", async ({
    page,
  }) => {
    const stamp = String(Date.now()).slice(-6);
    const partnerCode = `DUAL-${stamp}`;
    const itemCode = `ITM-${stamp}`;

    await signInAs(page, "rina.utami@demo.athera.local");

    // 1. Partners workflow: create dual supplier+customer partner restricted to NUSA-JKT
    await page.goto(`/w/${TENANT_NUSA_ID}/${ENTITY_NUSA_JKT_ID}/partners`);
    await expect(page.getByRole("heading", { level: 1 })).toHaveText(
      /Mitra bisnis|Business Partners/,
    );

    await page.getByLabel(/Kode mitra|Partner code/).fill(partnerCode);
    await page.getByLabel(/Nama badan hukum|Legal company name/).fill(`PT Karya Niaga Utama ${stamp}`);
    await page.getByLabel(/Nama tampilan|Display name/).fill(`Karya Niaga ${stamp}`);
    await page.getByLabel(/Pelanggan|Customer/).check();
    await page.getByLabel(/Cakupan perusahaan|Company scope/).selectOption("RESTRICTED_ENTITIES");
    await page.getByRole("button", { name: /Simpan mitra baru|Save new partner/ }).click();

    await expect(page.locator("h2", { hasText: partnerCode })).toBeVisible();
    await page.getByLabel(/Nama kontak|Contact name/).fill("Dian permata");
    await page.getByLabel(/Email kontak|Contact email/).fill("dian@karyaniaga.demo.local");
    await page.getByRole("button", { name: /Tambah kontak|Add contact/ }).click();
    await expect(page.getByText("Dian permata")).toBeVisible();

    await page.getByLabel(/Izinkan sebagai pemasok|Allow as supplier/i).check();
    await page.getByLabel(/Izinkan sebagai pelanggan|Allow as customer/i).check();
    await page.getByRole("button", { name: /Simpan profil perusahaan|Save company profile/ }).click();

    const partnerRow = page.locator("tbody tr", { hasText: partnerCode });
    await expect(partnerRow).toContainText(/Pemasok & pelanggan|Supplier & customer/);
    await expect(partnerRow).toContainText(/Bisa beli|Purchasing eligible/);
    await expect(partnerRow).toContainText(/Bisa jual|Sales eligible/);

    const desktopPartnersClipped = await page.evaluate(() =>
      Array.from(document.querySelectorAll(".overflow-x-auto")).some((el) => el.scrollWidth > el.clientWidth + 1),
    );
    expect(desktopPartnersClipped).toBe(false);
    await page.evaluate(() => window.scrollTo(0, 0));
    await page.screenshot({ path: path.join(evidenceDir, "s03-partners-desktop.png"), fullPage: true });

    await page.setViewportSize({ width: 390, height: 844 });
    const mobilePartnersOverflow = await page.evaluate(() => document.documentElement.scrollWidth > window.innerWidth);
    expect(mobilePartnersOverflow).toBe(false);
    await page.evaluate(() => window.scrollTo(0, 0));
    await page.screenshot({ path: path.join(evidenceDir, "s03-partners-mobile.png"), fullPage: true });
    await page.setViewportSize({ width: 1280, height: 800 });

    // 2. Items & units workflow: create stock item, set 1 BOX = 24 PCS, verify 3 BOX = 72 PCS live
    await page.goto(`/w/${TENANT_NUSA_ID}/${ENTITY_NUSA_JKT_ID}/catalog`);
    await expect(page.getByRole("heading", { level: 1 })).toHaveText(
      /Katalog barang & satuan satuan|Item catalogue & units of measure/,
    );

    await page.getByLabel(/^Kode barang$|^Item code$/).fill(itemCode);
    await page.getByLabel(/^Nama barang \/ jasa$|^Item \/ service name$/i).fill(`Kardus Kemasan Standar ${stamp}`);
    await page.locator("#new-item-scope").selectOption("RESTRICTED_ENTITIES");
    await page.getByRole("button", { name: /Simpan item katalog|Save catalogue item/ }).click();

    await expect(page.locator("h2", { hasText: itemCode })).toBeVisible();
    await page.locator("#conv-factor").fill("24");
    await page.getByRole("button", { name: /Simpan konversi|Save conversion/ }).click();
    await expect(page.getByText(/1 BOX = 24 PCS/)).toBeVisible();

    await page.getByLabel(/Kuantitas sumber|Source quantity/).fill("3");
    await page.getByRole("button", { name: /Hitung ke satuan dasar|Convert to base unit/ }).click();
    await expect(page.getByTestId("uom-conversion-result")).toContainText("3 BOX = 72 PCS");
    await expect(page.getByTestId("uom-conversion-result")).toContainText("3 BOX");

    await page.getByLabel(/Izinkan pengadaan|Allow purchase orders/).check();
    await page.getByLabel(/Izinkan penjualan|Allow sales/).check();
    await page.getByRole("button", { name: /Simpan kebijakan perusahaan|Save company policy/ }).click();
    const itemRow = page.locator("tbody tr", { hasText: itemCode });
    await expect(itemRow).toContainText(/Beli diizinkan|Purchase allowed/);

    const desktopCatalogClipped = await page.evaluate(() =>
      Array.from(document.querySelectorAll(".overflow-x-auto")).some((el) => el.scrollWidth > el.clientWidth + 1),
    );
    expect(desktopCatalogClipped).toBe(false);
    await page.evaluate(() => window.scrollTo(0, 0));
    await page.screenshot({ path: path.join(evidenceDir, "s03-catalog-desktop.png"), fullPage: true });
    fs.copyFileSync(path.join(evidenceDir, "s03-catalog-desktop.png"), path.join(reviewDir, "desktop.png"));

    await page.setViewportSize({ width: 390, height: 844 });
    const mobileCatalogOverflow = await page.evaluate(() => document.documentElement.scrollWidth > window.innerWidth);
    expect(mobileCatalogOverflow).toBe(false);
    await page.evaluate(() => window.scrollTo(0, 0));
    await page.screenshot({ path: path.join(evidenceDir, "s03-catalog-mobile.png"), fullPage: true });
    fs.copyFileSync(path.join(evidenceDir, "s03-catalog-mobile.png"), path.join(reviewDir, "mobile.png"));
  });

  test("S03-E2E-02 U2 on NUSA-SBY sees read-only restrictions and U1 is denied foreign SMDR master URL", async ({
    page,
  }) => {
    await signInAs(page, "budi.santoso@demo.athera.local");

    await page.goto(`/w/${TENANT_NUSA_ID}/${ENTITY_NUSA_SBY_ID}/partners`);
    await expect(page.getByText(/Mode baca saja|Read-only mode/)).toBeVisible();
    await expect(page.getByRole("button", { name: /Simpan mitra baru|Save new partner/ })).toHaveCount(0);

    const restrictedPartner = page.locator("tbody tr", { hasText: "PT-DUAL-001" });
    await expect(restrictedPartner).toContainText(/Tidak layak di perusahaan ini|Ineligible here/);
    const viewDetailsBtn = restrictedPartner.getByRole("button", { name: /Lihat rincian|View details/ });
    await expect(viewDetailsBtn).toBeVisible();
    await viewDetailsBtn.click();
    await expect(page.getByRole("heading", { name: /PT-DUAL-001/ })).toBeVisible();
    await page.evaluate(() => window.scrollTo(0, 0));
    await page.screenshot({ path: path.join(evidenceDir, "s03-readonly-restricted-desktop.png"), fullPage: true });

    await page.goto(`/w/${TENANT_NUSA_ID}/${ENTITY_NUSA_SBY_ID}/catalog`);
    await expect(page.getByText(/Mode baca saja|Read-only mode/)).toBeVisible();
    await expect(page.getByRole("button", { name: /Simpan item katalog|Save catalogue item/ })).toHaveCount(0);
    const restrictedItem = page.locator("tbody tr", { hasText: "ITM-RES-002" });
    await expect(restrictedItem).toContainText(/Diblokir di perusahaan ini|Blocked here/);
    const viewItemBtn = restrictedItem.getByRole("button", { name: /Lihat satuan & kebijakan|View unit & policy/ });
    await expect(viewItemBtn).toBeVisible();
    await viewItemBtn.click();
    await expect(page.getByRole("heading", { name: /ITM-RES-002/ })).toBeVisible();

    await signOut(page);

    await signInAs(page, "rina.utami@demo.athera.local");
    await page.goto(`/w/${TENANT_SMDR_ID}/${ENTITY_SMDR_BDG_ID}/partners`);
    await expect(page.locator("main").getByRole("alert")).toContainText(
      /Ruang kerja tidak tersedia|Workspace scope unavailable/,
    );
    const body = await page.locator("main").innerText();
    expect(body).not.toContain("SMDR");
    expect(body).not.toContain("Logistik Priangan");
  });
});
