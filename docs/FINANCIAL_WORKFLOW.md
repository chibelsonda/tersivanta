# Financial workflow

Assessments are immutable snapshots of fee policy results. Ledger entries reconcile assessments, payments, credits, subsidies, refunds and reversals. Payment gateway providers must verify signed webhooks and idempotency keys server-side; no frontend total or simulated success is authoritative. Provider credentials and institution-specific payment procedures remain deployment configuration.

The implemented foundation exposes institution-scoped account summaries, generates one assessment per confirmed student-term enrollment from server-supplied rates, and posts payments as negative ledger entries. Payment commands require a unique idempotency key, reject amounts above the outstanding balance, and update assessment status to `Partially paid` or `Paid`. Gateway webhooks, reversals, subsidies, and configurable fee-policy storage remain hardening work.
