import { describe, expect, it } from "vitest";
import { MESSAGES } from "@/lib/i18n/messages";

const ENGINEERING_ID_PATTERN =
  /\b(?:OD[- ]?\d{2}|ATH-CR-\d+|DEC-P2P-\d+|S\d{2}|M[1-7]|(?:Gate|Gerbang) [12]|Product Owner)\b/i;

const ENGINEERING_JARGON_PATTERN =
  /\b(?:owner sign-off|fail-closed|default-deny|synthetic fixture|concurrency-safe)\b|data sintetis|ter-seed|diserialisasi/i;

function collectStringLeaves(value: unknown, path: string, out: Array<[string, string]>): void {
  if (typeof value === "string") {
    out.push([path, value]);
    return;
  }
  if (Array.isArray(value)) {
    value.forEach((entry, index) => collectStringLeaves(entry, `${path}[${index}]`, out));
    return;
  }
  if (value && typeof value === "object") {
    for (const [key, entry] of Object.entries(value as Record<string, unknown>)) {
      collectStringLeaves(entry, path ? `${path}.${key}` : key, out);
    }
  }
}

describe("product copy", () => {
  for (const [locale, dictionary] of Object.entries(MESSAGES)) {
    it(`${locale} display values carry no engineering decision identifiers`, () => {
      const leaves: Array<[string, string]> = [];
      collectStringLeaves(dictionary, "", leaves);
      const offenders = leaves.filter(
        ([, value]) => ENGINEERING_ID_PATTERN.test(value) || ENGINEERING_JARGON_PATTERN.test(value),
      );
      expect(
        offenders.map(([path, value]) => `${locale}:${path} = ${value}`),
        `engineering identifiers in ${locale} copy`,
      ).toEqual([]);
    });
  }
});
