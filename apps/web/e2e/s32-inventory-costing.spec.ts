import path from "node:path";
import { expect, test } from "@playwright/test";

const tenant = "aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaa01";
const entity = "aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaa101";
const workspace = `/w/${tenant}/${entity}`;
const evidence = path.resolve(__dirname, "../../../docs/evidence/S32");
const password = process.env.ATHERA_DEMO_PASSWORD ?? "AtheraDemo!2026";

test("S32 prepares a standard cost version and enforces an independent reviewer", async ({ page }) => {
  await page.goto("/login");
  await page.getByLabel(/Email perusahaan|Work email/).fill("budi.santoso@demo.athera.local");
  await page.getByLabel(/Kata sandi|Password/).fill(password);
  await page.getByRole("button", { name: /Masuk ke Athera|Sign in to Athera/ }).click();
  await expect(page).toHaveURL(/\/$/);

  await page.goto(`${workspace}/catalog`);
  const code = `STD-${Date.now().toString().slice(-8)}`;
  await page.getByLabel(/^Kode barang$|^Item code$/).fill(code);
  await page.getByLabel(/^Nama barang \/ jasa$|^Item \/ service name$/i).fill("S32 standard cost stock");
  await page.getByRole("button", { name: /Simpan item katalog|Save catalogue item/ }).click();
  await expect(page.locator("h2", { hasText: code })).toBeVisible();
  await page.getByRole("combobox", { name: /Metode penilaian persediaan|Inventory costing method/i }).selectOption("STANDARD");
  await page.getByRole("button", { name: /Simpan metode|Save method/ }).click();

  const panel = page.getByRole("region", { name: /Versi biaya standar|Standard cost versions/ });
  await panel.getByLabel(/Tanggal berlaku|Effective date/).fill("2026-12-01");
  await panel.getByLabel(/Biaya standar|Standard unit cost/).fill("55250.4375");
  await panel.getByLabel(/Bukti dasar biaya|Cost basis reference/).fill("S32 reviewed acquisition cost benchmark");
  await panel.getByRole("button", { name: /Siapkan versi|Prepare version/ }).click();
  await expect(panel).toContainText("S32 reviewed acquisition cost benchmark");
  await expect(panel).toContainText(/Draf|Draft/);
  await panel.screenshot({ path: path.join(evidence, "standard-cost-draft.png") });

  const approve = panel.getByRole("button", { name: /Setujui versi|Approve version/ });
  const department = panel.getByLabel(/Departemen varians|Variance department/);
  if (await approve.isDisabled() && await department.count()) {
    await department.selectOption({ index: 1 });
  }
  await approve.click();
  const dialog = page.getByRole("dialog", { name: /Verifikasi ulang diperlukan|Re-authentication required/ });
  await expect(dialog).toBeVisible();
  await dialog.locator("#step-up-password").fill(password);
  await dialog.getByRole("button", { name: /^Verifikasi$|^Verify$/ }).click();
  await expect(dialog).toContainText(/Verifikasi berhasil|Verification succeeded|fresh verification/i);
  await dialog.getByRole("button", { name: /^Tutup$|^Close$/ }).click();
  await approve.click();
  await expect(panel.getByRole("alert")).toContainText(/approver must differ from the preparer/i);

  await page.goto(`${workspace}/finance`);
  await page.getByRole("tab", { name: /Biaya Persediaan|Inventory Costing/ }).click();
  const queue = page.getByRole("tabpanel", { name: /Biaya Persediaan|Inventory Costing/ });
  await expect(queue.getByRole("region", { name: /Versi biaya standar|Standard cost versions/ })).toContainText(code);

  await page.goto(`${workspace}/inventory`);
  const landed = page.getByRole("region", { name: /Alokasi biaya perolehan|Landed cost allocations/ });
  await landed.getByRole("button", { name: /Siapkan alokasi|Prepare allocation/ }).click();
  await landed.getByLabel(/Dasar alokasi|Allocation basis/).selectOption("WEIGHT");
  await expect(landed.getByLabel(/Tagihan biaya sumber|Source expense bill/)).toBeVisible();
  await expect(landed.getByRole("group", { name: /Baris penerimaan bernilai|Valued receipt lines/ })).toBeVisible();
  await expect(landed.getByRole("button", { name: /Simpan draf|Save draft/ })).toBeDisabled();
  await landed.screenshot({ path: path.join(evidence, "landed-cost-preparation.png") });
});
