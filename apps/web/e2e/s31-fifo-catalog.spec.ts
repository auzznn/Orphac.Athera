import path from "node:path";
import { expect, test } from "@playwright/test";

test("S31 configures FIFO for an unposted stocked item", async ({ page }) => {
  await page.goto("/login");
  await page.getByLabel(/Email Perusahaan|Work Email/).fill("budi.santoso@demo.athera.local");
  await page.getByLabel(/Kata Sandi|Password/).fill(process.env.ATHERA_DEMO_PASSWORD ?? "AtheraDemo!2026");
  await page.getByRole("button", { name: /Masuk ke Athera|Sign in to Athera/ }).click();
  await expect(page).toHaveURL(/\/$/);

  const tenant = "aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaa01";
  const entity = "aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaa101";
  await page.goto(`/w/${tenant}/${entity}/catalog`);
  const code = `FIFO-${Date.now().toString().slice(-8)}`;
  await page.getByLabel(/^Kode Barang$|^Item Code$/).fill(code);
  await page.getByLabel(/^Nama Barang \/ Jasa$|^Item \/ Service Name$/).fill("S31 FIFO test stock");
  await page.getByRole("button", { name: /Simpan Item Katalog|Save Catalogue Item/ }).click();
  await expect(page.locator("h2", { hasText: code })).toBeVisible();

  const method = page.getByRole("combobox", { name: /Metode penilaian persediaan|Inventory costing method/ });
  await expect(method).toHaveValue("MOVING_AVERAGE");
  await method.selectOption("FIFO");
  await page.getByRole("button", { name: /Simpan metode|Save method/ }).click();
  await expect(page.getByRole("definition").filter({ hasText: /^FIFO$/ })).toBeVisible();
  await expect(page.getByRole("button", { name: /Simpan metode|Save method/ })).toBeDisabled();
  await page.screenshot({ path: path.resolve(__dirname, "../../../docs/evidence/S31/catalog-fifo.png") });
});
