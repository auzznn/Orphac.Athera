import { test as base, expect } from "@playwright/test";

/**
 * S51 CSP guard (auto fixture): every spec that imports `test` from this module
 * collects console messages matching Content-Security-Policy/Refused-to patterns
 * plus pageerror events, and fails the test if any were seen. Attribute styles
 * are allowlisted via style-src-attr; anything else is a real regression.
 */
export const test = base.extend<{ cspGuard: void }>({
  cspGuard: [
    async ({ page }, use) => {
      const violations: string[] = [];
      page.on("console", (msg) => {
        if (/Content Security Policy|Refused to/i.test(msg.text())) {
          violations.push(msg.text());
        }
      });
      page.on("pageerror", (err) => {
        violations.push(`pageerror: ${err.message}`);
      });
      await use();
      expect(violations, "CSP violations / page errors must be empty").toEqual([]);
    },
    { auto: true },
  ],
});

export { expect };
