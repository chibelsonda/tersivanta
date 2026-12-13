# Business rules

- Public resource identifiers are UUIDs. The API checks the account's institution and applicable campus, department, and individual ownership.
- Each admission application retains its requirement checklist at submission. A required item needs verified evidence or a recorded in-person check.
- Final acceptance enforces the term, campus, and program quota and creates or links one student in the applicant's institution. Conditional acceptance leaves the application open and does not reserve a seat.
- An institution can require a verified admission checklist and recommendation from one staff member before another makes the final acceptance decision. Withdrawing required evidence clears the recommendation.
- An accepted applicant can activate student access on their own verified account. Activation honors institutional MFA, replaces the old sessions, and opens the student portal.
- Enrollment confirmation requires approval, rechecks capacity, and reserves the selected seats in one transaction.
- With independent enrollment confirmation enabled, the staff account that recorded approval cannot confirm that registration. Approvals made before actor tracking remain confirmable.
- Tuition comes from the applicable term or program schedule, and assessed rates are stored with the account.
- Financial corrections append ledger entries that reference the original payment.
- Faculty grade commands require a class assignment. Students can see only their published grades.
- Published curriculum versions are fixed. A replacement applies to newly assigned students while historical assignments are retained.
