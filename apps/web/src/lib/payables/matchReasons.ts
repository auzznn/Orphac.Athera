// Localizes server three-way-match blocking reasons shaped as `code: detail`.
// Stand-alone labels live in payables.errors; interpolating templates for the
// exact known producer shapes live in payables.matchReasonDetails. Business
// facts (line numbers, item codes, amounts, periods) are captured as strings
// so nothing is reformatted or dropped. Unknown or unparsable reasons are
// returned verbatim — never hidden or replaced by a generic label.

function fill(template: string, facts: Record<string, string>): string {
  return template.replace(/\{(\w+)\}/g, (_, name) => facts[name] ?? `{${name}}`);
}

const STATIC_DETAIL_REASONS = new Set([
  "od04_anomalous_valuation_pool_blocked: Valuation pool is blocked and requires Product Owner resolution (ATH-CR-004).",
  "bill_lines_required: At least one matched receipt bill line is required.",
  "withholding_exceeds_gross_bill: Net AP payable after withholding tax must be strictly positive.",
]);

const EXTRACTORS: Record<string, (detail: string) => Record<string, string> | null> = {
  dq_exceeds_unbilled_accepted_capacity: (detail) => {
    const m = detail.match(
      /^Line #(\d+) \((.+)\) bills (\S+) vs remaining unbilled accepted capacity (\S+)\.$/,
    );
    return m ? { line: m[1], item: m[2], billed: m[3], remaining: m[4] } : null;
  },
  bd_header_difference_blocked: (detail) => {
    const m = detail.match(
      /^Declared gross \((.+)\) differs from computed subtotal\+PPN \((.+)\) by (.+ IDR) under OD-03\.$/,
    );
    return m ? { declared: m[1], computed: m[2], difference: m[3] } : null;
  },
  invalid_bill_line_values: (detail) => {
    const m = detail.match(/^Line #(\d+) \((.+)\) requires positive quantity, unit price, and net amount\.$/);
    return m ? { line: m[1], item: m[2] } : null;
  },
  duplicate_accrual_line_in_bill: (detail) => {
    const m = detail.match(/^Receipt accrual line on '([^']+)' cannot appear more than once on the same bill\.$/);
    return m ? { item: m[1] } : null;
  },
  ppn_tax_blocked: (detail) => {
    const m = detail.match(/^Line #(\d+) PPN tax code failed OD-07 validation\.$/);
    return m ? { line: m[1] } : null;
  },
  pph_withholding_blocked: (detail) => {
    const m = detail.match(/^Line #(\d+) withholding tax code failed OD-07 validation\.$/);
    return m ? { line: m[1] } : null;
  },
  account_not_postable: (detail) => {
    const m = detail.match(/^Account '([^']+)' \((.+)\) must be active and postable\.$/);
    return m ? { account: m[1], purpose: m[2] } : null;
  },
  period_closed: (detail) => {
    const m = detail.match(/^Fiscal period '([^']+)' is '([^']+)' and refuses postings\.$/);
    return m ? { period: m[1], status: m[2] } : null;
  },
  od04_anomalous_valuation_pool_blocked: (detail) => {
    const m = detail.match(
      /^Pool has anomalous state \(Qty=(.+), CarryingValue=(.+)\) blocked by OD-04 \(ATH-CR-004\)\.$/,
    );
    return m ? { quantity: m[1], value: m[2] } : null;
  },
  od04_valuation_floor_breached: (detail) => {
    const m = detail.match(
      /^Invoice negative price adjustment \((\S+)\) would reduce carrying value \((\S+)\) on (\S+) units to zero or negative; blocked under OD-04\.$/,
    );
    return m ? { adjustment: m[1], carrying: m[2], quantity: m[3] } : null;
  },
};

export function formatMatchBlockingReason(
  reason: string,
  errors: Record<string, string>,
  details: Record<string, string> = {},
): string {
  const separator = reason.indexOf(": ");
  const code = separator > 0 ? reason.slice(0, separator) : reason;
  const detail = separator > 0 ? reason.slice(separator + 2) : "";

  if (!detail) {
    return Object.hasOwn(errors, code) ? errors[code] : reason;
  }
  // Details that are fixed boilerplate without business facts collapse to the
  // stand-alone label; nothing is lost because the detail carries no data.
  if (STATIC_DETAIL_REASONS.has(reason) && Object.hasOwn(errors, code)) {
    return errors[code];
  }
  const template = Object.hasOwn(details, code) ? details[code] : undefined;
  const extract = Object.hasOwn(EXTRACTORS, code) ? EXTRACTORS[code] : undefined;
  if (!template || !extract) {
    return reason;
  }
  const facts = extract(detail);
  if (!facts) {
    return reason;
  }
  return fill(template, facts);
}
