import { expect, Page } from "@playwright/test";

const SIGN_OUT_NAME = /^(Keluar|Sign out)$/;

export async function signOut(page: Page) {
  await page.getByRole("complementary").getByRole("button", { name: SIGN_OUT_NAME }).click();
  await page.getByRole("dialog").getByRole("button", { name: SIGN_OUT_NAME }).click();
  await expect(page).toHaveURL(/\/login$/);
}

export async function changeProfileLanguage(
  page: Page,
  language: "English" | "Bahasa Indonesia",
) {
  const profile = await page.context().newPage();
  try {
    await profile.goto("/profile");
    await profile.getByRole("button", { name: language, exact: true }).click();
    await profile
      .getByRole("dialog")
      .getByRole("button", { name: /^(Ganti bahasa|Change language)$/ })
      .click();
    await expect(page.locator("html")).toHaveAttribute(
      "lang",
      language === "English" ? "en" : "id",
    );
  } finally {
    await profile.close();
  }
}
