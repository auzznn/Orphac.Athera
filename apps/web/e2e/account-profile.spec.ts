import { expect, test, type Page } from "@playwright/test";
import { changeProfileLanguage, signOut } from "./account-actions";

const EMAIL = "rina.utami@demo.athera.local";
const PASSWORD = process.env.ATHERA_DEMO_PASSWORD || "AtheraDemo!2026";

async function signIn(page: Page) {
  await page.goto("/login");
  await page.getByLabel(/Email Perusahaan|Work Email/).fill(EMAIL);
  await page.getByLabel(/Kata Sandi|Password/).fill(PASSWORD);
  await page.getByRole("button", { name: /Masuk ke Athera|Sign in to Athera/ }).click();
  await page.waitForURL((u) => !u.pathname.includes("/login"), { timeout: 20000 });
}

test.describe("Account profile, language/theme and sign-out confirmations", () => {
  test("unauthenticated /profile redirects to /login", async ({ page }) => {
    await page.goto("/profile");
    await expect(page).toHaveURL(/\/login$/);
  });

  test("theme preference is confirmed and persists across reloads", async ({ page }, testInfo) => {
    await signIn(page);
    await page.goto("/profile");

    const appearance = page.getByRole("group", { name: /Tampilan|Appearance/ });
    await appearance.getByRole("button", { name: /Gelap|Dark/ }).click();
    const dialog = page.getByRole("dialog");
    await expect(dialog).toContainText(/Ganti tampilan ke Gelap\?|Switch to Dark\?/);
    await dialog.getByRole("button", { name: /Ganti tampilan|Change appearance/ }).click();
    await expect(page.locator("html")).toHaveAttribute("data-theme", "dark");
    await expect
      .poll(() => page.evaluate(() => window.localStorage.getItem("athera.theme")))
      .toBe("dark");
    await page.screenshot({
      path: testInfo.outputPath("dark-theme-profile.png"),
      fullPage: true,
    });

    await page.reload();
    await expect(page.locator("html")).toHaveAttribute("data-theme", "dark");
    await appearance.getByRole("button", { name: /Terang|Light/ }).click();
    await expect(dialog).toContainText(/Ganti tampilan ke Terang\?|Switch to Light\?/);
    await dialog.getByRole("button", { name: /Ganti tampilan|Change appearance/ }).click();
    await expect(page.locator("html")).toHaveAttribute("data-theme", "light");
  });

  test("profile language + rail collapse + confirmed sign-out", async ({ page }, testInfo) => {
    const out = (name: string) => testInfo.outputPath(name);
    await signIn(page);
    await page.setViewportSize({ width: 1440, height: 900 });

    // Expanded desktop: brand link present in rail
    const rail = page.getByRole("complementary");
    const brandLink = rail.getByRole("link", { name: "Athera" });
    await expect(brandLink).toBeVisible();

    // Collapse: whole brand link leaves the accessible UI; expand button remains
    await page.getByRole("button", { name: /Ciutkan sidebar|Collapse sidebar/ }).click();
    await expect(brandLink).toBeHidden();
    await expect(
      rail.getByRole("button", { name: /Buka sidebar|Expand sidebar/ }),
    ).toBeVisible();

    // Collapse persists across reload: rail restored to 60px, brand still hidden
    await page.reload();
    await expect(
      rail.getByRole("button", { name: /Buka sidebar|Expand sidebar/ }),
    ).toBeVisible();
    await expect(rail).toHaveCSS("width", "60px");
    await expect(brandLink).toBeHidden();

    // Collapsed avatar link opens the account profile
    await rail.getByRole("link", { name: /Profil akun|Account profile/ }).click();
    await expect(page).toHaveURL(/\/profile$/);
    await expect(
      page.getByRole("heading", { name: /Profil akun|Account profile/ }),
    ).toBeVisible();
    await expect(
      page.locator("#main-content").getByText("rina.utami@demo.athera.local"),
    ).toBeVisible();
    await page.evaluate(() => document.fonts.ready.then(() => true));
    await page.screenshot({ path: out("collapsed-rail-desktop.png") });
    await expect(
      rail.getByRole("link", { name: /Profil akun|Account profile/ }),
    ).toHaveAttribute("aria-current", "page");

    // No language group inside the sidebar anymore
    await expect(rail.getByRole("group", { name: /Bahasa|Language/ })).toHaveCount(0);

    // Clicking the already-selected language opens no dialog
    const langHeading = page.getByRole("heading", { name: /Bahasa tampilan|Display language/ });
    await expect(langHeading).toBeVisible();
    await page.getByRole("button", { name: "Bahasa Indonesia", exact: true }).click();
    await expect(page.getByRole("dialog")).toHaveCount(0);

    // Selecting the other language opens a named dialog, Cancel focused
    const englishBtn = page.getByRole("button", { name: "English", exact: true });
    await englishBtn.click();
    const dialog = page.getByRole("dialog");
    await expect(dialog).toBeVisible();
    await expect(dialog).toContainText(/Ganti bahasa ke English\?|Switch to English\?/);
    const cancelBtn = dialog.getByRole("button", { name: /^(Batal|Cancel)$/ });
    await expect(cancelBtn).toBeFocused();
    await page.screenshot({ path: out("language-confirm-dialog.png") });

    // Tab stays inside the modal
    for (let i = 0; i < 4; i += 1) {
      await page.keyboard.press("Tab");
    }
    const stillInside = await page.evaluate(() => {
      const dlg = document.querySelector("dialog[open]");
      return dlg?.contains(document.activeElement) ?? false;
    });
    expect(stillInside).toBe(true);

    // Escape cancels: no change, focus returns to the language option
    await page.keyboard.press("Escape");
    await expect(dialog).toBeHidden();
    await expect(englishBtn).toBeFocused();
    await expect(page.locator("html")).toHaveAttribute("lang", "id");

    // Cancel button cancels the same way
    await englishBtn.click();
    await expect(dialog).toBeVisible();
    await cancelBtn.click();
    await expect(dialog).toBeHidden();
    await expect(englishBtn).toBeFocused();
    await expect(page.locator("html")).toHaveAttribute("lang", "id");

    // Confirm switch -> locale flips and persists across reload
    await englishBtn.click();
    await dialog.getByRole("button", { name: /^(Ganti bahasa|Change language)$/ }).click();
    await expect(page.locator("html")).toHaveAttribute("lang", "en");
    await page.reload();
    await expect(page.locator("html")).toHaveAttribute("lang", "en");

    // Cross-tab helper switches back to Indonesian
    await changeProfileLanguage(page, "Bahasa Indonesia");
    await expect(page.locator("html")).toHaveAttribute("lang", "id");

    // Mobile 390 with persisted collapse: brand mark in top bar, lockup in drawer
    await page.setViewportSize({ width: 390, height: 844 });
    await page.goto("/profile");
    const banner = page.getByRole("banner");
    await expect(banner.getByRole("link", { name: "Athera" })).toBeVisible();
    await expect(banner.locator('img[src$="athera-mark-small.svg"]')).toBeVisible();
    await expect(
      page.getByRole("heading", { name: /Profil akun|Account profile/ }),
    ).toBeVisible();
    await page.evaluate(() => document.fonts.ready.then(() => true));
    await page.screenshot({ path: out("profile-mobile-390.png"), fullPage: true });
    const overflow = await page.evaluate(
      () => document.documentElement.scrollWidth > window.innerWidth,
    );
    expect(overflow).toBe(false);

    await page.getByRole("button", { name: /Buka menu navigasi|Open navigation menu/ }).click();
    const drawer = page.getByRole("complementary");
    await expect(drawer.getByRole("link", { name: "Athera" })).toBeVisible();
    await expect(drawer.getByRole("link", { name: /Profil akun|Account profile/ })).toBeVisible();
    await page.screenshot({ path: out("mobile-drawer-profile.png") });

    // Sign-out from drawer: Escape cancels only the dialog, opener keeps focus, drawer stays open
    const signOutBtn = drawer.getByRole("button", { name: /^(Keluar|Sign out)$/ });
    await signOutBtn.click();
    const soDialog = page.getByRole("dialog");
    await expect(soDialog).toBeVisible();
    await expect(soDialog).toContainText(/Keluar dari Athera\?|Sign out of Athera\?/);
    await page.keyboard.press("Escape");
    await expect(soDialog).toBeHidden();
    await expect(drawer).toBeVisible();
    await expect(signOutBtn).toBeFocused();

    // Session still valid after a cancelled sign-out
    await expect(page).not.toHaveURL(/\/login$/);

    // Confirm ends the session
    await signOutBtn.click();
    await soDialog.getByRole("button", { name: /^(Keluar|Sign out)$/ }).click();
    await expect(page).toHaveURL(/\/login$/);
  });

  test("sign-out failure shows error and retry succeeds", async ({ page }) => {
    await signIn(page);
    await page.route("**/api/auth/logout", (route) =>
      route.fulfill({ status: 500, contentType: "application/json", body: "{}" }),
    );
    const rail = page.getByRole("complementary");
    await rail.getByRole("button", { name: /^(Keluar|Sign out)$/ }).click();
    await page.getByRole("dialog").getByRole("button", { name: /^(Keluar|Sign out)$/ }).click();
    await expect(page.locator("#main-content").getByRole("alert")).toContainText(
      /Gagal mengakhiri sesi|Failed to sign out/,
    );
    await page.unroute("**/api/auth/logout");
    await signOut(page);
  });
});
