# Implementation progress

## 2026-12-07

- Completed reference audit of Class Pilot and the Tersivanta React template.
- Created the implementation plan and feature matrix.
- Started a new Tersivanta modular monolith in the empty destination workspace.
- Implemented the first vertical slice: dashboard, student directory, admission queue, enrollment draft/confirmation boundary, and shared workspace shell.
- Added PostgreSQL/EF Core foundation, scoped public UUIDs, seed data, API DTOs, validation and optimistic enrollment confirmation constraints.
- Added JWT bearer login for the development vertical slice, protected dashboard/student/admission/enrollment controllers, and a real API-backed login form. MFA and full permission policy administration remain hardening work.
- Completed the Phase 2 academic catalog slice with institution-scoped programs, subjects, campuses and academic terms API projections plus a live tabbed React workspace.
- Completed the admissions review slice with typed queue/detail DTOs, required-document verification, decision validation, decision history, and accepted-applicant conversion into a student record.
- Completed the Student 360 slice with an institution-scoped detail projection, linked admission conversion history, enrollment history, and a dedicated profile route from the student directory.
- Completed the scheduling slice with scheduled class offering fields, a typed schedule command, room/instructor overlap validation, the `SchedulingFoundation` migration, and a live schedule editor.
- Completed the finance slice with term-linked assessments, exact decimal account summaries, confirmed-enrollment assessment generation, idempotent payment posting, balance enforcement, the `FinanceFoundation` migration, and a live finance workspace.
- Completed the scholarships slice with institution-scoped programs, confirmed-enrollment applications, maximum-award and stacking-policy validation, auditable decisions, the `ScholarshipsFoundation` migration, demo seed data, and a live review workspace.
- Completed the faculty and grading slice with institution faculty, offering assignments, confirmed-enrollment gradebooks, guarded draft/submitted/approved/published transitions, the `FacultyGradingFoundation` migration, demo assignments, and a live gradebook workspace.
- Standardized API contracts against the applicable Class Pilot conventions: `ApiResponse<T>`, `PagedResponse<T>`, base controller response helpers, FluentValidation field errors, exception-to-envelope middleware, and typed feature response classes.
- Verification after Phase 2: `npm run build` and `dotnet build backend/Tersivanta.Api.csproj --no-restore` passed. The backend build still reports the existing NU1900 warning because NuGet vulnerability metadata is unavailable in the sandbox.
- Verified `npm run build` and `dotnet build backend/Tersivanta.Api.csproj --no-restore` after the admissions and typed-response changes. The `AdmissionsLifecycle` migration is present and contains the conversion field plus requirements and decision tables.
- Completed the Vue-to-React migration using the inspected `tersivanta-react` reference for the shell, theme, responsive behavior and workspace composition. Migrated authentication, dashboard, admissions, students, enrollment, academics, scheduling, finance, scholarships and faculty/grading routes to native React/TypeScript, removed Vue/Pinia dependencies and source files, and retained the existing API integrations.
- Added enrollment draft validation and item removal endpoints. Validation now checks draft state, empty selections, live capacity and overlapping meeting schedules before confirmation; the React wizard synchronizes draft items and surfaces authoritative validation issues.
- Completed the enrollment prerequisite and approval boundary with institution-scoped subject prerequisite records, published-grade prerequisite checks, draft submission, registrar/admin approval, and React API methods for the lifecycle commands. The existing direct draft confirmation remains compatible for the registrar workspace while submitted drafts require approval before confirmation.
- Added the registrar document-request slice with scoped request creation, request queue summaries, idempotent issuance, issuer audit linkage, the `RegistrarDocumentRequests` migration, and a responsive React/Tailwind workspace at `/app/registrar`.
- Added the NSTP and graduation evaluation slice with term/component-scoped NSTP records, configurable program required units, published-grade unit calculations, explicit deficiency snapshots, the `NstpGraduationFoundation` migration, and a responsive React/Tailwind workspace at `/app/graduation`.
- Added the services slice with institution-scoped service requests, current-term office clearances, status commands, duplicate prevention, handler audit linkage, the `ServicesAndClearances` migration, and a responsive React/Tailwind workspace at `/app/services`.
- Replaced the report-center placeholder with institution-scoped term reporting, program/admission breakdowns, finance and grade-release indicators, and an authorized enrollment CSV export at `/app/reports`.
- Added the administration foundation with admin-only user role/activation commands, institution-scoped audit events, the `AdministrationAudit` migration, a development administrator seed account, and a React/Tailwind access workspace at `/app/settings`.
- Completed the admissions assessment slice with submitted document metadata, entrance exam scheduling/results, interview scheduling/results, server validation, the `AdmissionAssessmentLifecycle` migration, and connected review-drawer controls.
- Added short-lived access tokens with hashed, rotating refresh sessions, refresh/revoke endpoints, the `RefreshSessions` migration, frontend retry-once token renewal, and explicit refresh-session revocation on sign out.
- Added single-use hashed password-reset and email-verification tokens, generic anti-enumeration responses, refresh-session invalidation after password reset, the `PasswordRecoveryEmailVerification` migration, anonymous React recovery/verification routes, and a configurable production email-delivery boundary. Development-only responses expose action tokens for local testing.
- Added protected TOTP MFA setup/status/enable/disable endpoints, optional MFA verification during login, the `MfaSecurity` migration, and an administrator security panel using the shared Headless UI controls.
- Expanded academics into a curriculum builder with program subject placement, required/elective and semester metadata, prerequisite CRUD with circular-dependency protection, demo curriculum seed data, the `CurriculumBuilder` migration, and connected Tailwind/Headless UI controls.
- Added provider-neutral finance payment intents with idempotent webhook reconciliation, payment transaction status tracking, and auditable scholarship/TES allocations; tuition allocations post as finance ledger credits through the `FinancePaymentIntegrationsScholarshipAllocations` migration.
- Added configurable faculty workload limits with assignment enforcement and an auditable published-grade correction queue with registrar/admin approval or rejection through the `FacultyWorkloadAndGradeCorrections` migration.
- Added registrar-generated official document artifacts with scoped, envelope-wrapped base64 downloads, issuance metadata and idempotent download availability through the `RegistrarDocumentDownloads` migration.
- Added graduation approval requests with eligibility gating, registrar/admin approve/reject decisions, institution-scoped reviewer linkage and connected workspace actions through the `GraduationApprovalWorkflow` migration.
- Added institution-scoped service announcements with draft/publish lifecycle, audience and expiry validation, and connected announcement management in the service desk through the `ServiceAnnouncements` migration.
- Added admin bulk CSV user provisioning with hashed temporary passwords, audit events, MFA enrollment visibility, and an institution-wide mandatory-MFA toggle guarded against unenrolled active accounts through the `AdministrationProvisioningAndMfaPolicy` migration.
- Added a configurable identity email-delivery boundary for password-reset and email-verification links. Development remains token-assisted for local testing; outside development, the API requires an HTTPS webhook, API key and web-app URL configuration.
- Completed the role-aware portal boundary with authenticated student, faculty, applicant and operations entry points, persisted login identity context, and removal of hardcoded shell/dashboard identity text.
- Tightened API authorization with role allowlists across academic, admissions, dashboard, enrollment, faculty, finance, scheduling, scholarship, student, and service controllers; institution scoping remains enforced in each service.
- Added centralized audit coverage for successful authenticated POST, PUT, PATCH and DELETE API requests, recording institution, actor, endpoint and response status without request-body or credential logging.

## Remaining

Added production startup CORS configuration requirements, a global API-envelope rate limiter, a configurable production identity email-delivery boundary, controller-level role allowlists and centralized authenticated-mutation audit coverage. Deployment-specific provider/database configuration remains deployment hardening work.

## 2026-12-13 implementation-guide follow-up

- Kept React and Vite as required by `AGENTS.md` and moved API contracts into `src/services/api.ts`.
- Corrected the enrollment approval-to-confirmation path. Added transactional seat changes, a waitlist, cancellation, audited amendments, tuition estimates, and a printable Certificate of Registration.
- Added PostgreSQL concurrency checks, conflict responses, serializable ledger writes, tuition schedules and assessment snapshots, installment schedules, printable payment acknowledgments, refunds, and reversals.
- Added configurable institution, campus, college and department assignments, account and office scopes, assignment-based faculty grade access, and account-scoped student and applicant workflows.
- Added applicant registration and verification, application submission, private document uploads and downloads, and a role-aware portal route.
- Added real dashboard aggregates, student directory paging and filters, controlled transfers and subject crediting, curriculum versions and corequisites, academic policy, room capacity and laboratory configuration, and graduation subject and clearance checks.
- Added printable registrar templates, workflow notifications in the app, versioned scholarship policies and renewals, filtered reporting with CSV and Excel downloads, and previewable CSV/Excel institutional imports with row errors and import history.
- Added PostgreSQL workflow tests, including competing last-seat enrollment and payment requests. Workflow fixtures use disposable schemas on the dedicated test database.

### Verification

Frontend type checking, lint, formatting, production build, and all five
frontend tests passed. The backend build and whitespace check passed. All
seven API tests passed against the dedicated PostgreSQL test configuration,
including the four new migrations and demo seeding. The browser smoke test
passed sign-in, dashboard rendering, directory create dialog, search, CSV
export, mobile width, Excel export, and rendering of enrollment and the
notification inbox.

### Open guide requirements

- Institution administrators can configure ten workflow operations for existing roles and enable independent admission and enrollment review. Custom role definitions, per-campus permission assignments beyond existing account scope, and additional configurable approval paths remain open.
- Finance still needs provider-side refund execution and automated payout matching. The API and UI support PayMongo hosted checkout. Live verification requires an approved merchant account and credentials.
- Scholarship policies support versioned caps, covered benefits, a configurable grade threshold, and renewal checks. Full subsidy disbursement and reconciliation remain open.
- The admissions portal has online applications and document intake. Applicant ranking, detailed Philippine addresses and education history, and a configurable admissions calendar remain open.
- Additional student profile details, hold and leave processing, cross-enrollment, subject withdrawal and academic exceptions remain open. Faculty advising, availability planning, assignment-based teaching calendars, and grade components also remain open.
- The graduation workspace supports configurable passing grades, unit requirements, and a single honors threshold. Graduation batches, degree-specific honors classifications, and signed graduate records remain open.
- More occupational, academic performance, and government-format reports are needed. Official CHED formats and institution-approved registrar templates and signatories require institution validation.
- Workflow updates appear in the in-app inbox. Email for workflow events, private-document retention and deletion policies, expanded responsive and accessibility verification, and the complete §36 test matrix remain open.

## Applicant-to-student workflow

- Administrators can manage institution-wide requirements or target a specific applicant type. Each application retains the document names and required flags from submission. Existing applications retain their checklist through the migration.
- Administrators can configure final acceptance limits by academic term, campus, and program. A blank limit is unlimited. A zero limit pauses final acceptance. Concurrent decisions cannot allocate more seats than the configured quota.
- Admissions staff verify a matching uploaded file or record an in-person check. Reversing file verification returns any linked checklist entries to pending.
- Conditional acceptance permits the applicant to complete their checklist. Final acceptance alone creates or links a student and assigns the current curriculum version. Repeating a final acceptance returns the existing student and preserves one decision record.
- Accepted applicants can activate student access from their own portal. Activation checks the institution's authenticator policy, rotates the account session, and opens the student portal. Students can create an enrollment draft when the institution allows self-enrollment.

All nine API tests passed against the local PostgreSQL test database.
The admissions tests cover checklist snapshots, evidence verification, repeated
acceptance, quota concurrency, cross-campus and cross-institution access,
and enrollment under the newly activated student session.

A browser walkthrough against a disposable PostgreSQL schema completed
requirement and quota configuration, applicant registration, email verification,
application submission, evidence upload and review, acceptance, student account
activation, and creation of an enrollment draft.

## Workflow permissions and independent review

- Institution-wide administrators can change staff role permissions for admission recommendations and decisions, enrollment approval and confirmation, grade approval, publication and corrections, graduation decisions, and scholarship decisions and allocations.
- The API applies the permissions to existing sessions and preserves institution, campus, and department scope. Configuration changes are audited with the actor and settings changed.
- Institutions can require a recommendation before final admission and independent enrollment confirmation. A recommendation requires a verified checklist and is cleared when required evidence is withdrawn. Admission acceptance retains the quota and student-linking transaction. Enrollment confirmation retains the seat reservation transaction.
- The current-term enrollment review queue shows actionable submissions and approvals within the staff account's scope. Older approvals that predate approver tracking remain eligible for confirmation.

## Daily collections

- The Finance workspace reports scoped payments, refunds, reversals, and net collections by Philippine posting date. The paged report links each payment to its printable acknowledgment.
- PostgreSQL integration tests verify financial totals, page consistency, exact midnight boundaries, and campus and institution isolation.

All 12 API tests and five frontend tests passed. The build, lint, and
formatting checks passed. A browser walkthrough verified the staff permission
changes, applicant-to-student activation, enrollment prerequisite rejection,
independent approval and confirmation, and daily collection totals after a
payment and refund.

## Cashier reconciliation

- Accounting and administration staff can compare the ledger against a verified
  net amount and record the source reference and discrepancy explanation.
- Reconciliation history is scoped by institution, campus, department, and
  Philippine posting day. Saved reviews retain their ledger totals and actor.
  A changed ledger marks the previous review for follow-up. Concurrent and
  stale submissions return a conflict, and a retry creates only one review.
- Institution-wide administrators can create, rename, and retire payment
  methods for manual recording. New payments can select active methods.
  Ledger entries, corrections, and acknowledgments preserve the label entered
  at posting time.

All 14 API tests and five frontend tests passed, with no pending EF model
changes. A browser walkthrough verified discrepancy entry, renewed review
after late payment activity, review history, payment method retirement, and
the original method on the posted payment acknowledgment.

## PayMongo hosted checkout

- Students can open checkout for their own assessed balance. Authorized staff
  can open, recover, refresh, or close a checkout in Finance.
- The integration verifies signed webhook events and provider status checks
  before posting a ledger payment. Retries reuse the original checkout, and
  duplicate notifications do not duplicate the payment.
- Sandbox and live settings are institution-specific. Live checkout requires
  an explicit deployment setting and approved credentials. The local tests use
  an isolated test database and a simulated provider.

All 15 API tests and five frontend tests passed. The local browser walkthrough
opened a sandbox checkout from the student portal, checked that the ledger
remained unpaid, confirmed a simulated paid provider response, and opened the
student receipt.
