# S40 Owner acceptance script

Use a disposable workspace with an open accounting period, a dedicated bank operating GL account, and separate maker and checker users. Do not use real credentials or upload real bank statements.

1. **Import:** Save a per-bank CSV mapping and import a synthetic statement with a verified opening and closing balance. Reimport the payload, reimport an existing transaction in a different payload, and try a later statement with the wrong opening balance. Expect all three to fail without a journal or payment change.
2. **Classify:** Propose ordered rules with two descriptions that can both match a line. Before independent approval, the draft must not classify the line. After approval, confirm that only the first matching rule applies.
3. **Post:** Propose a charge or interest with the appropriate expense or revenue offset and dimensions. Confirm that the maker cannot approve the proposal and no journal exists while pending. Reject one proposal; approve a new one as the independent checker. Confirm one balanced journal traceable to the statement line, and that replay does not create another journal.
4. **Reconcile:** Attempt to finalize with an unresolved line or with an unequal ledger and statement closing balance. Both must fail. Once all lines and the commercial ledger agree in the statement currency, finalize with a reason. Confirm the immutable frozen state and retained proof; neither the statement nor its match may be changed.
5. **Check controls:** Try a standard manual journal on the mapped operating or outbound clearing account. It must fail. Generate a simulated supplier payment file and verify it does not release or reconcile the payment, change AP, or post a journal.
6. **Review:** Use desktop and 390px-wide layouts. Confirm that pending, approved, rejected, and frozen states remain legible and that an unauthorized user cannot perform privileged actions.

Owner acceptance and production rollout are separate from the engineering gate. MT940 and CAMT.053 are deferred; live provider connectivity remains gated in S41.
