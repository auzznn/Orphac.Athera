import { type Page } from "@playwright/test";

export function financialPeriodRow(page: Page, periodCode: string) {
  return page.locator("tbody tr").filter({ has: page.getByText(periodCode, { exact: true }) });
}
