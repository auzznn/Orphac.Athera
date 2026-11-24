import { expect, type Locator, type Page } from "@playwright/test";

export async function confirmAndRetry(page: Page, action: Locator, password: string) {
  await action.click();
  const dialog = page.getByRole("dialog", { name: /Verifikasi Ulang Diperlukan|Re-authentication Required/ });
  await dialog.getByLabel(/Kata Sandi Akun|Account Password/).fill(password);
  await dialog.getByRole("button", { name: /^(Verifikasi|Verify)$/ }).click();
  await dialog.getByRole("button", { name: /^(Tutup|Close)$/ }).click();
  await expect(dialog).not.toBeVisible();
  await action.click();
}
