import { describe, expect, it } from "vitest";
import { formatMatchBlockingReason } from "@/lib/payables/matchReasons";
import { MESSAGES } from "@/lib/i18n/messages";

const en = MESSAGES["en-US"].payables;
const id = MESSAGES["id-ID"].payables;

describe("formatMatchBlockingReason", () => {
  it("renders natural DQ detail with quantities and no spurious period", () => {
    const out = formatMatchBlockingReason(
      "dq_exceeds_unbilled_accepted_capacity: Line #1 (ITM-VALVE-01) bills 110.000000 vs remaining unbilled accepted capacity 100.000000.",
      en.errors,
      en.matchReasonDetails,
    );
    expect(out).toContain("line 1 (ITM-VALVE-01)");
    expect(out).toContain("110.000000");
    expect(out).toContain("100.000000");
    expect(out).not.toContain("100.000000.");
    expect(out).not.toContain("{");
  });

  it("renders signed BD header difference preserving IDR strings", () => {
    const out = formatMatchBlockingReason(
      "bd_header_difference_blocked: Declared gross (12,500,000 IDR) differs from computed subtotal+PPN (12,600,000 IDR) by -100,000 IDR under OD-03.",
      en.errors,
      en.matchReasonDetails,
    );
    expect(out).toContain("12,500,000 IDR");
    expect(out).toContain("12,600,000 IDR");
    expect(out).toContain("-100,000 IDR");
    expect(out).not.toContain("OD-03");
  });

  it("renders closed or locked period with period code and status", () => {
    const out = formatMatchBlockingReason(
      "period_closed: Fiscal period 'FY-2026-10' is 'LOCKED' and refuses postings.",
      id.errors,
      id.matchReasonDetails,
    );
    expect(out).toContain("FY-2026-10");
    expect(out).toContain("LOCKED");
    expect(out).toContain("menolak posting baru");
  });

  it("renders OD-04 valuation floor detail preserving adjustment, carrying value and quantity", () => {
    const out = formatMatchBlockingReason(
      "od04_valuation_floor_breached: Invoice negative price adjustment (-4500.2500) would reduce carrying value (4000.0000) on 12.000000 units to zero or negative; blocked under OD-04.",
      en.errors,
      en.matchReasonDetails,
    );
    expect(out).toContain("-4500.2500");
    expect(out).toContain("4000.0000");
    expect(out).toContain("12.000000");
    expect(out).not.toContain("OD-04");
  });

  it("keeps unknown detail shapes verbatim so no business fact is lost", () => {
    const raw = "dq_exceeds_unbilled_accepted_capacity: some unexpected future shape 999";
    expect(formatMatchBlockingReason(raw, en.errors, en.matchReasonDetails)).toBe(raw);
  });

  it("keeps unknown codes verbatim", () => {
    const raw = "totally_new_code: free text detail";
    expect(formatMatchBlockingReason(raw, en.errors, en.matchReasonDetails)).toBe(raw);
  });

  it("returns localized stand-alone label for a bare known code with no placeholders", () => {
    const out = formatMatchBlockingReason("bill_lines_required", en.errors, en.matchReasonDetails);
    expect(out).toBe(en.errors.bill_lines_required);
    expect(out).not.toContain("{");
    const outId = formatMatchBlockingReason(
      "dq_exceeds_unbilled_accepted_capacity",
      id.errors,
      id.matchReasonDetails,
    );
    expect(outId).not.toContain("{");
    expect(outId).toContain("Selisih kuantitas");
  });

  it("collapses the static anomalous-pool boilerplate to the standalone label in both locales", () => {
    const raw =
      "od04_anomalous_valuation_pool_blocked: Valuation pool is blocked and requires Product Owner resolution (ATH-CR-004).";
    expect(formatMatchBlockingReason(raw, en.errors, en.matchReasonDetails)).toBe(
      "Stock valuation needs review before this bill can post.",
    );
    expect(formatMatchBlockingReason(raw, id.errors, id.matchReasonDetails)).toBe(
      "Valuasi stok perlu ditinjau sebelum faktur ini dapat diposting.",
    );
  });

  it("renders the anomalous-pool state detail preserving quantity and carrying value in both locales", () => {
    const raw =
      "od04_anomalous_valuation_pool_blocked: Pool has anomalous state (Qty=12.000000, CarryingValue=-4500.2500) blocked by OD-04 (ATH-CR-004).";
    const outEn = formatMatchBlockingReason(raw, en.errors, en.matchReasonDetails);
    expect(outEn).toBe("Stock valuation needs review: quantity 12.000000, carrying value -4500.2500.");
    const outId = formatMatchBlockingReason(raw, id.errors, id.matchReasonDetails);
    expect(outId).toContain("12.000000");
    expect(outId).toContain("-4500.2500");
    expect(outId).not.toContain("OD-04");
    expect(outId).not.toContain("ATH-CR");
  });

  it("collapses exact static bill-lines and withholding boilerplate to standalone labels", () => {
    expect(
      formatMatchBlockingReason(
        "bill_lines_required: At least one matched receipt bill line is required.",
        en.errors,
        en.matchReasonDetails,
      ),
    ).toBe(en.errors.bill_lines_required);
    expect(
      formatMatchBlockingReason(
        "withholding_exceeds_gross_bill: Net AP payable after withholding tax must be strictly positive.",
        en.errors,
        en.matchReasonDetails,
      ),
    ).toBe(en.errors.withholding_exceeds_gross_bill);
  });

  it("returns the standalone label for bare counterparty NPWP and self-approval codes", () => {
    expect(formatMatchBlockingReason("counterparty_npwp_required_for_rate", en.errors, en.matchReasonDetails)).toBe(
      "This tax rule requires the business partner’s NPWP.",
    );
    expect(formatMatchBlockingReason("counterparty_npwp_required_for_rate", id.errors, id.matchReasonDetails)).toBe(
      "Aturan pajak ini memerlukan NPWP mitra usaha.",
    );
    const self = formatMatchBlockingReason("four_eyes_self_approval_forbidden", en.errors, en.matchReasonDetails);
    expect(self).toContain("Independent approval");
    expect(self).not.toContain("OD-");
  });

  it("is not confused by the reserved constructor key", () => {
    const raw = "constructor: crafted detail";
    expect(formatMatchBlockingReason(raw, en.errors, en.matchReasonDetails)).toBe(raw);
    expect(formatMatchBlockingReason("constructor", en.errors, en.matchReasonDetails)).toBe("constructor");
  });

  it("never emits unresolved placeholders in either locale for known shapes", () => {
    const samples: Array<[string, string]> = [
      ["dq_exceeds_unbilled_accepted_capacity", "Line #2 (SKU-9) bills 5 vs remaining unbilled accepted capacity 4."],
      ["invalid_bill_line_values", "Line #3 (SKU-1) requires positive quantity, unit price, and net amount."],
      ["duplicate_accrual_line_in_bill", "Receipt accrual line on 'SKU-2' cannot appear more than once on the same bill."],
      ["ppn_tax_blocked", "Line #4 PPN tax code failed OD-07 validation."],
      ["pph_withholding_blocked", "Line #5 withholding tax code failed OD-07 validation."],
      ["account_not_postable", "Account '2100' (diterima, belum ditagih Clearing) must be active and postable."],
    ];
    for (const dict of [en, id]) {
      for (const [code, detail] of samples) {
        const out = formatMatchBlockingReason(`${code}: ${detail}`, dict.errors, dict.matchReasonDetails);
        expect(out).not.toMatch(/\{|\}/);
      }
    }
  });
});
