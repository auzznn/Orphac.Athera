# S33 pass instructions — fixed assets

Agent rehearsal: PASS — `../UAT-AGENT-RUN/S33-RESULT.md`. Script: `../S33/UAT.md`.

## Inspect
1. Manual journal to control 1500 → 409 fixed_asset_control_posting_blocked (probe it yourself in Finance → Journals).
2. FA-UAT-001 capitalized 12M from expense journal JRN-2026-12-00022.
3. Asset B lifecycle: Nov depreciation 500k JRN-2026-11-00051; impairment 2.3M → carry 9.2M; respread exactly 400k/month (23 months); disposal at 5M proceeds, loss 4.2M JRN-2026-12-00025; reversal restored carry; fiscal row UNREVIEWED.
4. Cross-module: capitalized expense bill rejected for landed cost (409 landed_cost_source_capitalized).
5. Scope: SBY fixed asset count 0.

## Re-verify
- Prepare a December depreciation run: planned impact exactly 900k (A 500k + B 400k). Note you CANNOT approve it — future-dated 2026-12-31. This is the documented time paradox, not a bug → decision D3.

## Deviations to accept or reject
- Lifecycle executed on past-dated November asset B; month-end/next-month sequencing impossible in one real-time session.

## Sign-off
PASS / FAIL / CONDITIONAL: ______  Signature: ______________  Date: ______
