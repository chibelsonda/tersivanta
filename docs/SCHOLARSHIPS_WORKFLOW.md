# Scholarship workflow

The current slice provides an institution-scoped scholarship review boundary for the active academic term.

- Programs are configured with a code, benefit description, maximum award and stacking policy.
- Applications are unique per student, program and term and require confirmed enrollment.
- Approvals require a positive award amount no greater than the configured maximum.
- Non-stacking programs reject approval when the student already has another active award for the same term.
- Rejections require a reason; approval and rejection timestamps are stored on the application.
- The API uses the shared response envelope and FluentValidation field-error format.

TES allocation workflows, disbursement schedules, document evidence and richer eligibility rules remain subsequent phases.
