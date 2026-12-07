# Faculty and grading workflow

The current slice provides a scoped teaching-load and gradebook boundary for the active academic term.

- Faculty members are institution-scoped and can be assigned to class offerings.
- Grade rows are created for confirmed enrollment items and accept numeric grades from 0 to 100.
- Gradebooks transition in order: `Draft` → `Submitted` → `Approved` → `Published`.
- A transition requires every confirmed student in the offering to have a grade.
- Approved and published grade rows cannot be edited through the draft command.
- The API uses the shared response envelope and FluentValidation field-error format.

Faculty workload limits, role-specific write policies, grade correction requests, and transcript publication remain subsequent phases.
