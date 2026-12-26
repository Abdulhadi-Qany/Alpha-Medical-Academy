# Financial Reconciliation

## Reconciliation Targets
- Internal payment transactions vs provider records
- Captured amounts, refund records
- Subscription renewals, payout records
- Provider fees where available

## Reconciliation Cases
- Internal success but provider missing
- Provider success but internal pending
- Duplicate transactions, duplicate webhooks
- Refund amount mismatch, payout mismatch
- Currency mismatch, incorrect earnings
- Missing invoice, orphaned records

## Reconciliation Workflow
1. Retrieve/import authorized provider data
2. Match records using trusted references
3. Compare amounts and currencies
4. Identify mismatches
5. Create reconciliation exceptions
6. Review exceptions
7. Resolve via authorized actions
8. Record resolution reasons
9. Preserve reconciliation history

## Safety
- Don't silently modify records to force reconciliation
- Don't auto-issue refunds/payouts from unexplained mismatches
