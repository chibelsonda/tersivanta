# Database schema

The foundation uses UUID public identifiers and PostgreSQL `numeric(14,2)` for money. Core relationships are:

```text
Institution -> Campuses -> Programs -> Subjects
Institution -> AcademicTerms
Student -> StudentProgramHistories
Applicant -> AdmissionApplications
Student + AcademicTerm -> Enrollment -> EnrollmentItems -> ClassOfferings
Student + AcademicTerm -> Assessment -> LedgerEntries
```

`class_offerings` carries the current schedule assignment (`meeting_days`, `start_time`, `end_time`, `room_code`, `instructor_name`). Schedule updates are validated against other offerings in the same academic term before they are persisted.

`students.student_number`, `applicants.email`, `(student_id, academic_term_id)` for active enrollments, and `(enrollment_id, class_offering_id)` for active enrollment items are unique. Enrollment confirmation is transactional and must re-check seat availability. Posted ledger rows are append-only; corrections use reversal/adjustment rows.

The planned full data dictionary and ERD extend the logical tables described in the reference `docs/DATABASE_SCHEMA.md`; implementation is added module-by-module so migrations remain reviewable.
