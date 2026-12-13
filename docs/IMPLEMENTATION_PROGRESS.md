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

- Access uses predefined roles with institution, campus, department, and clearance-office assignments. Configurable permission definitions and configurable approval paths still need implementation.
- Finance still needs payment-provider checkout adapters, provider-side refund execution, cashier reconciliation workspaces, and deployment-specific settlement verification. Refund operations currently record refunds in the institutional ledger.
- Scholarship policies support versioned caps, covered benefits, a configurable grade threshold, and renewal checks. Full subsidy disbursement and reconciliation remain open.
- The admissions portal has online applications and document intake. Program quotas, applicant ranking, detailed Philippine addresses and education history, and a configurable admissions calendar remain open.
- Additional student profile details, hold and leave processing, cross-enrollment, subject withdrawal and academic exceptions remain open. Faculty advising, availability planning, assignment-based teaching calendars, and grade components also remain open.
- The graduation workspace supports configurable passing grades, unit requirements, and a single honors threshold. Graduation batches, degree-specific honors classifications, and signed graduate records remain open.
- More occupational, academic performance, and government-format reports are needed. Official CHED formats and institution-approved registrar templates and signatories require institution validation.
- Workflow updates appear in the in-app inbox. Email for workflow events, private-document retention and deletion policies, expanded responsive and accessibility verification, and the complete §36 test matrix remain open.
