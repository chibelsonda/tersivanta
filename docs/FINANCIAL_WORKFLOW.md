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

Institution-wide administrators create, rename, and retire manually recorded
payment methods in **Payment methods** in Finance. For example, an institution
can add Cash, Bank transfer, GCash, or Maya for payments it already receives.
Only active methods are available for a new payment. A posted entry, its
acknowledgment, and any correction retain the original method name. Entries
without a recorded method remain unclassified.

The Finance workspace includes **Daily collections** for institution
administrators and accounting staff. It shows payments, refunds, reversals,
and the resulting net across terms for the selected Philippine posting day.
The totals cover all matching entries in the account's campus and department
scope and the table pages through those same entries. Payment references open
their printable acknowledgments.

In **Reconciliation**, select the posting date and the campus or department
scope. Enter the net amount verified from the register or settlement statement
and its reference. A difference requires an explanation. Each review saves the
ledger totals, the verified amount, the reviewer, and the posting scope without
changing any payment entry. Institution-wide users can select a campus or
department to read that scope's history.

New ledger activity marks the prior review as needing another review.
Corrections and further reviews preserve the previous snapshots. The API
rejects a new review when another review or ledger update has changed the data
since the totals were loaded.

## Online checkout

The student portal and Finance workspace open PayMongo Hosted Checkout for an
assessed balance. The API reserves one open checkout per account and term.
Staff can post other payments up to the balance available after that
reservation. The provider's confirmed expiry releases the reservation.

A verified PayMongo webhook or a server-side status check posts the payment
once. Returning from the hosted page leaves the payment pending until this
verification succeeds. If a separate ledger change reduces the balance before
a confirmed payment arrives, the confirmed amount is preserved as an account
credit. Accounting can recover an interrupted checkout by entering its
PayMongo session ID. The API retrieves that session and matches it to the
original request.

Hosted checkout supports an isolated sandbox and requires institution-specific
credentials. The existing provider-neutral API remains available for other
approved integrations. Automated provider refunds and payout matching remain
open. Hosted payments require a provider refund and settlement review.
[PayMongo hosted checkout](https://docs.paymongo.com/docs/payment-channels-hosted-checkout) and [webhook verification](https://docs.paymongo.com/docs/developer-tools-webhook-setup-management).
