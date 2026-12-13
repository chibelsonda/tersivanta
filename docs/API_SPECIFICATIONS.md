# API specifications

Base path: `/api/v1`. JSON contracts use public UUIDs and the shared Class Pilot-compatible response envelope:

```json
{
  "success": true,
  "message": "Optional message",
  "data": {},
  "meta": null,
  "errors": null
}
```

Paged responses use `data.items` and `data.total`. Validation failures return the same envelope with HTTP `422` and field-keyed `errors`. List endpoints accept bounded `page`, `pageSize`, `search` and allowlisted filters.

Implemented foundation endpoints:

| Method | Endpoint | Purpose |
| --- | --- | --- |
| GET | `/health` | liveness/readiness boundary |
| POST | `/api/v1/auth/login` | issue a short-lived access token and rotating refresh session |
| POST | `/api/v1/auth/refresh` | rotate a valid refresh session and issue a new access token |
| POST | `/api/v1/auth/revoke` | revoke a refresh session |
| POST | `/api/v1/auth/password-reset/request` | prepare a single-use, time-limited password reset token without revealing account existence |
| POST | `/api/v1/auth/password-reset/confirm` | consume a password reset token, update the password and revoke refresh sessions |
| POST | `/api/v1/auth/email-verification/resend` | prepare a single-use email verification token without revealing account existence |
| POST | `/api/v1/auth/email-verification/confirm` | consume an email verification token |
| GET | `/api/v1/auth/mfa/status` | read the authenticated user’s MFA status |
| POST | `/api/v1/auth/mfa/setup` | create a protected TOTP secret and authenticator URI |
| POST | `/api/v1/auth/mfa/enable` | verify a TOTP code and enable MFA |
| POST | `/api/v1/auth/mfa/disable` | verify a TOTP code and disable MFA |
| GET | `/api/v1/dashboard` | scoped dashboard projection |
| GET | `/api/v1/students` | paged student directory |
| GET | `/api/v1/students/{publicId}` | student 360 profile with admission conversion and enrollment history |
| GET | `/api/v1/admissions` | admission queue |
| GET | `/api/v1/admissions/{publicId}` | admission detail with requirement status |
| POST | `/api/v1/admissions/{publicId}/requirements/{requirementPublicId}/verify` | verify an admission requirement |
| POST | `/api/v1/admissions/{publicId}/decision` | record an auditable admission decision and convert accepted applicants to students |
| POST | `/api/v1/admissions/{publicId}/documents` | record submitted document metadata within the application scope |
| POST | `/api/v1/admissions/{publicId}/documents/{documentPublicId}/status` | verify or reject submitted document metadata |
| POST | `/api/v1/admissions/{publicId}/exams` | schedule an applicant entrance exam |
| POST | `/api/v1/admissions/{publicId}/exams/{examPublicId}/result` | record an exam result |
| POST | `/api/v1/admissions/{publicId}/interviews` | schedule an applicant interview |
| POST | `/api/v1/admissions/{publicId}/interviews/{interviewPublicId}/result` | record an interview result |
| GET | `/api/v1/academics/catalog` | institution-scoped programs, subjects, campuses and terms |
| POST | `/api/v1/academics/catalog/curriculum` | add a subject to an institution program curriculum |
| DELETE | `/api/v1/academics/catalog/curriculum/{publicId}` | remove a subject from a program curriculum |
| POST | `/api/v1/academics/catalog/prerequisites` | add a validated subject prerequisite without circular dependencies |
| DELETE | `/api/v1/academics/catalog/prerequisites/{publicId}` | remove a subject prerequisite |
| GET | `/api/v1/scheduling/offerings` | current-term sections and published meeting assignments |
| POST | `/api/v1/scheduling/offerings/{publicId}/schedule` | update days, time, room and instructor with overlap validation |
| GET | `/api/v1/enrollments/options` | current term, students and available class offerings |
| POST | `/api/v1/enrollments` | create a draft enrollment |
| GET | `/api/v1/enrollments/{publicId}` | read draft/current enrollment |
| POST | `/api/v1/enrollments/{publicId}/items` | add an offering to a draft enrollment |
| POST | `/api/v1/enrollments/{publicId}/confirm` | transactionally confirm enrollment |
| GET | `/api/v1/finance/overview` | scoped current-term student account summary |
| GET | `/api/v1/finance/students/{studentPublicId}/accounts/{termPublicId}` | assessment and ledger detail |
| POST | `/api/v1/finance/assessments` | generate an assessment from confirmed units and configured rates |
| POST | `/api/v1/finance/payments` | post an idempotent payment against an outstanding assessment |
| POST | `/api/v1/finance/payment-intents` | create a provider-neutral pending payment intent with an external payment identifier |
| POST | `/api/v1/finance/payment-webhooks/{provider}` | reconcile a signed provider settlement/failure webhook into the payment transaction and ledger |
| GET | `/api/v1/finance/checkout-sessions/availability` | Report whether the signed-in institution has hosted checkout and whether it is live. |
| GET | `/api/v1/finance/checkout-sessions?studentPublicId={id}&academicTermPublicId={id}` | Read the current account balance and checkout status. Students can access only their own account. |
| POST | `/api/v1/finance/checkout-sessions` | Open a checkout with the student and term UUIDs, the requested amount, and a `requestId` UUID reused for retries. |
| POST | `/api/v1/finance/checkout-sessions/{id}/refresh` or `/expire` | Check or close the PayMongo session using the provider API. |
| POST | `/api/v1/finance/checkout-sessions/{id}/recover` | An authorized administrator or accounting user can verify a supplied PayMongo `sessionId` and relink an interrupted checkout. |
| POST | `/api/v1/finance/payment-webhooks/paymongo/{institutionPublicId}` | Verify the raw webhook body with `Paymongo-Signature` and reconcile a paid checkout. Returns an acknowledgment envelope. |
| GET | `/api/v1/scholarships/overview` | scoped current-term scholarship programs and review queue |
| POST | `/api/v1/scholarships/applications` | create an application for a confirmed-enrolled student |
| POST | `/api/v1/scholarships/applications/{publicId}/decision` | approve or reject an application with award policy validation |
| POST | `/api/v1/scholarships/applications/{publicId}/allocations` | allocate an approved award by type; tuition allocations create auditable finance credits |
| GET | `/api/v1/faculty/grading/overview` | scoped current-term faculty, teaching loads and gradebooks |
| POST | `/api/v1/faculty/offerings/{offeringPublicId}/assignment` | assign an institution faculty member to a class offering |
| POST | `/api/v1/faculty/offerings/{offeringPublicId}/students/{studentPublicId}/grade` | save a draft grade for a confirmed enrollment item |
| POST | `/api/v1/faculty/offerings/{offeringPublicId}/submit` | submit a complete gradebook for review |
| POST | `/api/v1/faculty/offerings/{offeringPublicId}/approve` | approve submitted grades |
| POST | `/api/v1/faculty/offerings/{offeringPublicId}/publish` | publish approved grades and lock them |
| POST | `/api/v1/faculty/offerings/{offeringPublicId}/students/{studentPublicId}/grade-corrections` | submit a correction request for a published grade |
| POST | `/api/v1/faculty/grade-corrections/{publicId}/decision` | registrar/admin approve or reject a published-grade correction |
| GET | `/api/v1/reports/overview` | institution-scoped term report projections |
| GET | `/api/v1/reports/enrollment.csv` | authorized selected-term enrollment export |
| GET | `/api/v1/registrar/document-requests/{publicId}/download` | return an issued, institution-scoped generated document artifact in the shared envelope |
| POST | `/api/v1/graduation/students/{studentPublicId}/approval` | submit an eligible graduation evaluation for approval |
| POST | `/api/v1/graduation/approvals/{publicId}/decision` | registrar/admin approve or reject a graduation request |
| POST | `/api/v1/services/announcements` | create an institution-scoped service announcement draft |
| POST | `/api/v1/services/announcements/{publicId}/publish` | publish an institution-scoped service announcement |
| GET | `/api/v1/administration/overview` | admin-only users, supported roles and recent audit events |
| POST | `/api/v1/administration/users/{publicId}/access` | admin-only role/activation update with audit event |
| POST | `/api/v1/administration/users/provision` | admin-only CSV bulk user provisioning with hashed temporary passwords and audit events |
| POST | `/api/v1/administration/security/mfa-policy` | admin-only institution mandatory-MFA policy update guarded by active-user enrollment readiness |

All workflow transitions use explicit commands with server-side validation and authorization boundaries. Admission decisions are persisted as history rows; enrollment confirmation reserves seats in a transaction; authenticated mutations create institution-scoped audit events; payment webhooks require the configured `TERSIVANTA_PAYMENT_WEBHOOK_KEY`; tuition scholarship allocations create idempotent ledger credits. Password-reset and verification tokens are hashed at rest, single-use and time-limited; TOTP secrets are protected with ASP.NET Core Data Protection; production CORS requires `TERSIVANTA_ALLOWED_ORIGINS`; rate limiting returns `429` with the shared envelope. Production identity email delivery posts the selected template, recipient, expiry and action link to `TERSIVANTA_EMAIL_WEBHOOK_URL` using `TERSIVANTA_EMAIL_API_KEY`, with `TERSIVANTA_WEB_APP_URL` as the link origin.

## Implementation-guide follow-up endpoints

Collections and commands below use the existing authentication and response
conventions. CSV, Excel, and private file downloads return the appropriate
binary media type.

| Method | Resource | Operation |
| --- | --- | --- |
| GET | `/api/v1/dashboard?campusPublicId=&termPublicId=` | Query role-scoped dashboard aggregates |
| GET, POST | `/api/v1/students` | Filter, sort and paginate student records or create one |
| GET | `/api/v1/students/export.csv` | Export the scoped directory with the same filters |
| GET | `/api/v1/students/{id}/academic-history` | Read transfer and credit history |
| POST | `/api/v1/students/{id}/transfer` | Transfer a student and preserve the prior assignment |
| POST | `/api/v1/students/{id}/credits` | Credit an equivalent subject |
| POST | `/api/v1/academics/catalog/curriculum/versions` | Create a draft version. Versions are listed in the catalog response |
| POST | `/api/v1/academics/catalog/curriculum/versions/{id}/publish` | Make a version current for new assignments |
| POST | `/api/v1/enrollments/{id}/assessment-preview` | Quote the selected offering IDs from saved rates |
| GET, PUT, DELETE | `/api/v1/enrollments/{id}/waitlist` | Read the waitlist and use the offering ID suffix to join or leave |
| GET, POST | `/api/v1/enrollments/{id}/amendments` | Read or record authorized registration changes |
| POST | `/api/v1/enrollments/{id}/cancel` | Cancel and release applicable seats |
| GET, PUT | `/api/v1/finance/terms/{id}/tuition` | Read or configure a tuition schedule |
| PUT | `/api/v1/finance/assessments/{id}/installments` | Save a payment schedule |
| POST | `/api/v1/finance/payments/{id}/refund` or `/reverse` | Append a correction to a posted payment |
| GET | `/api/v1/payment-receipts/{id}` | Read a scoped payment acknowledgment |
| GET | `/api/v1/finance/payment-methods` | List active manual payment methods available in the signed-in institution. |
| GET | `/api/v1/finance/payment-methods/configuration` | List active and retired payment methods as an institution-wide administrator. |
| PUT | `/api/v1/finance/payment-methods` | Add or update a method as an institution-wide administrator. Send its `publicId` when editing, with `name` and `isActive`. |
| POST | `/api/v1/finance/payments` | Post a manual payment. An optional `paymentMethodPublicId` records an active method alongside the payment. |
| GET | `/api/v1/finance/collections?date=YYYY-MM-DD&page=1&pageSize=25` | Read posted payments, refunds, reversals, ledger totals, and the latest reconciliation for one Philippine posting day as an administrator or accounting staff member. Accepts optional `campusPublicId` and `departmentPublicId` filters. |
| GET | `/api/v1/finance/collections/reconciliations` | Page recorded reviews for the selected posting day and scope using the same query parameters. |
| POST | `/api/v1/finance/collections/reconciliations` | Record `verifiedNet`, `sourceReference`, and any discrepancy notes against the report's `snapshotToken` and `expectedRevision` (0 for the first review). Retries reuse the same submission `publicId`. A stale report or review returns HTTP 409. |
| POST | `/api/v1/auth/registration/applicant` | Create an applicant account where registration is enabled |
| GET | `/api/v1/portals/student` or `/applicant` | Read the signed-in account's portal |
| GET, POST | `/api/v1/portals/applicant/applications` | Submit an application with POST. Read own details with GET and an application ID suffix |
| POST | `/api/v1/admissions/{id}/files` | Upload an authorized admission file |
| GET | `/api/v1/admissions/{id}/files/{fileId}` | Download an authorized admission file |
| GET | `/api/v1/reports/datasets/{kind}` | Page a filtered report |
| GET | `/api/v1/reports/datasets/{kind}/export?format=csv` | Export the same dataset to CSV or XLSX |
| POST | `/api/v1/imports/{dataset}/preview` or `/commit` | Validate or atomically import a CSV or Excel application file |
| GET | `/api/v1/imports/history` | Read institution import history |
| GET | `/api/v1/notifications` | Read the account's workflow inbox |
| PUT | `/api/v1/administration/users/{id}/scope` | Set the campus, department, and clearance office scope |

## Admissions policy and student activation

| Method | Resource | Operation |
| --- | --- | --- |
| GET | `/api/v1/admissions/settings?termPublicId={id}` | Read requirement templates and quotas for the selected term. Institution administrators only. |
| PUT | `/api/v1/admissions/settings/requirements` | Add, edit, or retire a requirement template. Existing applications retain their checklist. |
| PUT | `/api/v1/admissions/settings/quotas` | Set a seat limit for a term, campus, and program. Use null for unlimited or 0 to pause new approvals. |
| POST | `/api/v1/admissions/{id}/requirements/{requirementPublicId}/verify` | Verify a checklist item against an already verified upload, or supply an in-person verification note. |
| POST | `/api/v1/admissions/{id}/decision` | Record a decision. Final acceptance reserves a quota seat and returns the linked student UUID. |
| POST | `/api/v1/portals/applicant/applications/{id}/activate-student` | Activate student access for the verified owner of an accepted application and return a new session. Accepts an authenticator code when required. |

## Workflow permissions and review

| Method | Resource | Operation |
| --- | --- | --- |
| GET | `/api/v1/workflow/access` | Return the current account's effective workflow operations and institution review rules |
| GET | `/api/v1/workflow/configuration` | Read role permissions and review settings as an institution-wide administrator |
| PUT | `/api/v1/workflow/permissions` | Set `operation`, `role`, and `allowed` for an eligible staff role |
| PUT | `/api/v1/workflow/rules` | Set `requireAdmissionRecommendation` and `requireIndependentEnrollmentConfirmation` |
| POST | `/api/v1/admissions/{id}/recommendation` | Record the required staff recommendation after verifying all required evidence |
| GET | `/api/v1/enrollments/review?page=1&pageSize=25` | Page current-term submissions and approvals within the caller's scope and permissions |

Restricted operations return HTTP 403. An ineligible transition, missing
recommendation, or repeated actor in an independent review returns HTTP 409.
