# Financial workflow

Institution administrators and accounting staff configure term defaults and
program-specific tuition schedules. Finance generates an assessment from
confirmed units and the effective schedule. The assessment stores the
applied rates and quantities. A registrar amendment records the old and new
assessment while checking balance and installment constraints.

Payments require an idempotency key and cannot exceed the outstanding
balance. Scholarships and tuition credits reduce the balance. Refunds and
full reversals record linked ledger entries under accounting authorization.
Installment schedules use fixed due dates and amounts. Ledger credits settle
the oldest installments first. Authorized accounts can print payment
acknowledgments from the ledger.

The payment-intent and webhook API records settlement events from a
configured integration. Provider checkout, transfer of refund funds, and
provider-specific settlement still require the institution's provider
adapter and credentials.
