# Business rules

- Public resource identifiers are UUIDs. The API checks the account's institution and applicable campus, department, and individual ownership.
- Admissions can link an accepted applicant to a student in the same institution. Required documents must be verified before acceptance.
- Enrollment confirmation requires approval, rechecks capacity, and reserves the selected seats in one transaction.
- Tuition comes from the applicable term or program schedule, and assessed rates are stored with the account.
- Financial corrections append ledger entries that reference the original payment.
- Faculty grade commands require a class assignment. Students can see only their published grades.
- Published curriculum versions are fixed. A replacement applies to newly assigned students while historical assignments are retained.
