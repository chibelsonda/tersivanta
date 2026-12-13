# Enrollment workflow

The three enrollment stages cover student selection, subject and schedule selection,
and review. An institution can allow students to create and submit their own
current-term enrollment. Registrars and administrators approve and confirm it.

Authorized staff open current-term submissions and approvals from the pending
review queue. Institutions can require a different staff member to confirm an
enrollment after approval. Approvals made before approver tracking remain
confirmable by authorized staff.

An enrollment moves from `Draft` to `Submitted`, `Approved`, then
`Confirmed`. The server checks student status, the term and campus,
maximum units, duplicate subjects, prerequisites, corequisites, schedule
overlap, waitlist priority, and capacity. Confirmation reserves seats in a
transaction. A concurrency conflict returns HTTP 409 so the user can
reload the current offering.

Students can join the waitlist from a current-term draft. A confirmed
student can open and print their Certificate of Registration. Registrar
amendments record the previous offerings, units and assessment before
changing a current-term registration. Cancellation releases seat
reservations when no assessment or grade prevents cancellation.

Tuition estimates use the saved fee schedule. The finance workspace posts
the assessment after confirmation.
