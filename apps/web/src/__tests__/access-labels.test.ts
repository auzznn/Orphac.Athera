import { readFileSync } from "node:fs";
import { dirname, resolve } from "node:path";
import { fileURLToPath } from "node:url";
import { describe, expect, it } from "vitest";
import {
  auditEventCodesMatching,
  AUDIT_EVENT_LABELS,
  permissionLabel,
  PERMISSION_LABELS,
  roleTemplateLabel,
  ROLE_TEMPLATE_LABELS,
  auditEventLabel,
} from "@/lib/i18n/accessLabels";

const repositoryRoot = resolve(dirname(fileURLToPath(import.meta.url)), "../../../..");
const permissionSource = readFileSync(
  resolve(repositoryRoot, "src/Orphac.Athera.Modules/Identity/EntityAccessGrant.cs"),
  "utf8",
);
const roleSource = readFileSync(
  resolve(repositoryRoot, "src/Orphac.Athera.Modules/Identity/RoleTemplates.cs"),
  "utf8",
);

function extractConstantValues(source: string): string[] {
  return [...source.matchAll(/public\s+const\s+string\s+\w+\s*=\s*"([^"]+)"\s*;/g)].map(
    (match) => match[1],
  );
}

const locales = ["en-US", "id-ID"] as const;

function expectCompleteLabels(
  labels: Record<(typeof locales)[number], Record<string, string>>,
  expectedCodes: string[],
) {
  for (const locale of locales) {
    expect(Object.keys(labels[locale]).sort()).toEqual([...expectedCodes].sort());
    for (const code of expectedCodes) {
      expect(labels[locale][code]?.trim(), `${locale}:${code}`).not.toBe("");
    }
  }
}

describe("access display labels", () => {
  it("covers every permission constant exactly once in both locales", () => {
    expectCompleteLabels(PERMISSION_LABELS, extractConstantValues(permissionSource));
  });

  it("covers every role template constant exactly once in both locales", () => {
    expectCompleteLabels(ROLE_TEMPLATE_LABELS, extractConstantValues(roleSource));
  });

  it("keeps every audit event label populated and in locale parity", () => {
    const enLabels = AUDIT_EVENT_LABELS["en-US"];
    const idLabels = AUDIT_EVENT_LABELS["id-ID"];
    expect(Object.keys(idLabels).sort()).toEqual(Object.keys(enLabels).sort());
    for (const [code, label] of Object.entries(enLabels)) {
      expect(label.trim(), `en-US:${code}`).not.toBe("");
      expect(idLabels[code]?.trim(), `id-ID:${code}`).not.toBe("");
    }
  });

  it("humanizes unknown permission, role, and event codes", () => {
    expect(permissionLabel("UNKNOWN_PERMISSION_CODE", "en-US")).toBe("Unknown permission code");
    expect(roleTemplateLabel("UNKNOWN_ROLE_TEMPLATE", "id-ID")).toBe("Unknown role template");
    expect(auditEventLabel("UNKNOWN_EVENT_CODE", "en-US")).toBe("Unknown event code");
  });

  it("matches audit event codes from English and Indonesian labels", () => {
    expect(auditEventCodesMatching("Supplier bill posted")).toContain("AP_BILL_POSTED");
    expect(auditEventCodesMatching("Tagihan pemasok diposting")).toContain("AP_BILL_POSTED");
    expect(auditEventCodesMatching("sUpPlIeR BiLl PoStEd")).toContain("AP_BILL_POSTED");
    expect(auditEventCodesMatching("")).toEqual([]);
    expect(auditEventCodesMatching("no matching event label")).toEqual([]);
  });
});
