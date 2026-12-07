import { describe, expect, it } from "vitest";
import { MESSAGES } from "@/lib/i18n/messages";
import { DEV_CONSOLE_MESSAGES } from "@/lib/i18n/devConsoleMessages";
import { OPERATOR_MESSAGES } from "@/lib/i18n/operatorMessages";
import { SETTINGS_MESSAGES } from "@/lib/i18n/settingsMessages";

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

function isRecord(value: unknown): value is Record<string, unknown> {
  return value !== null && typeof value === "object" && !Array.isArray(value);
}

function collectLocaleKeyMismatches(idValue: unknown, enValue: unknown, path = ""): string[] {
  if (Array.isArray(idValue) || Array.isArray(enValue)) {
    if (!Array.isArray(idValue) || !Array.isArray(enValue)) {
      return [`${path || "<root>"}: locale value shapes differ`];
    }

    const mismatches: string[] = [];
    const maxLength = Math.max(idValue.length, enValue.length);
    for (let index = 0; index < maxLength; index += 1) {
      const childPath = `${path}[${index}]`;
      if (index >= idValue.length) mismatches.push(`${childPath}: missing from id-ID`);
      else if (index >= enValue.length) mismatches.push(`${childPath}: missing from en-US`);
      else mismatches.push(...collectLocaleKeyMismatches(idValue[index], enValue[index], childPath));
    }
    return mismatches;
  }

  const idRecord = isRecord(idValue) ? idValue : null;
  const enRecord = isRecord(enValue) ? enValue : null;
  if (!idRecord && !enRecord) return [];
  if (!idRecord || !enRecord) return [`${path || "<root>"}: locale value shapes differ`];

  const mismatches: string[] = [];
  for (const key of new Set([...Object.keys(idRecord), ...Object.keys(enRecord)])) {
    const childPath = path ? `${path}.${key}` : key;
    const hasIdKey = Object.prototype.hasOwnProperty.call(idRecord, key);
    const hasEnKey = Object.prototype.hasOwnProperty.call(enRecord, key);
    if (!hasIdKey) mismatches.push(`${childPath}: missing from id-ID`);
    else if (!hasEnKey) mismatches.push(`${childPath}: missing from en-US`);
    else mismatches.push(...collectLocaleKeyMismatches(idRecord[key], enRecord[key], childPath));
  }
  return mismatches;
}

describe("product copy", () => {
  for (const [name, idMessages, enMessages] of [
    ["messages", MESSAGES["id-ID"], MESSAGES["en-US"]],
    ["settings messages", SETTINGS_MESSAGES["id-ID"], SETTINGS_MESSAGES["en-US"]],
    ["development console messages", DEV_CONSOLE_MESSAGES["id-ID"], DEV_CONSOLE_MESSAGES["en-US"]],
    ["operator console messages", OPERATOR_MESSAGES["id-ID"], OPERATOR_MESSAGES["en-US"]],
  ] as const) {
    it(`keeps ${name} keys in locale parity at every depth`, () => {
      expect(collectLocaleKeyMismatches(idMessages, enMessages)).toEqual([]);
    });
  }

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
