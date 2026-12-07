# Business rules

- Institution and campus scope is enforced in queries and commands; client-provided scope is never authoritative.
- An active student has at most one enrollment per academic term.
- A student cannot add the same class offering twice.
- Enrollment confirmation locks the current draft, re-checks capacity and writes all items in one transaction.
- Fees are calculated server-side and stored as an assessment snapshot using exact decimal arithmetic.
- Financial records are never deleted after posting; reversals and adjustments preserve history.
- Admission conversion must find an existing student by verified identity before creating one.
- Published grades require an approved correction workflow and retain revision history.
