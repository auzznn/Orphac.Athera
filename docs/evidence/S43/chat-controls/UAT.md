# Ask Athera D1–D6 acceptance walkthrough

Use a disposable demo database and the local test model. In the demo workspace, sign in as Rina and open Ask Athera from Procurement.

1. Ask which purchase orders are still open. Verify the answer arrives in the panel and its source opens the corresponding purchase order.
2. Open **Activity** above the answer. Verify it shows the elapsed time and the workspace and record lookups that took place. Mark the answer helpful, reload, and verify the selected feedback survives.
3. Send `Compare the sample quantities`. Verify the first line arrives while **Stop response** is still available. The finished answer should contain a bulleted list with emphasis and a two-column table. Repeat at mobile width and verify the table stays inside the conversation panel.
4. Edit that question to `Show a slow answer`. Verify the edited answer begins, then press **Stop response**. Verify **Response stopped** replaces the partial text. Reload and verify the conversation still shows the stopped run.
5. Use **Conversation version** to return to the earlier version. Verify the original sample question and formatted answer are present, and the helpful rating from the first turn is still selected. Select the edited version again and verify the stopped state returns.
6. Repeat in Bahasa Indonesia and with reduced motion. Verify the edit, stop, feedback, activity and version controls have readable labels and work by keyboard.

Product Owner acceptance is pending.
