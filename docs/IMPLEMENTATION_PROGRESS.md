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
- Added single-use hashed password-reset and email-verification tokens, generic anti-enumeration responses, refresh-session invalidation after password reset, the `PasswordRecoveryEmailVerification` migration, and anonymous React recovery/verification routes. Development-only responses expose action tokens for local testing; production still needs an email delivery provider.
- Added protected TOTP MFA setup/status/enable/disable endpoints, optional MFA verification during login, the `MfaSecurity` migration, and an administrator security panel using the shared Headless UI controls.
- Expanded academics into a curriculum builder with program subject placement, required/elective and semester metadata, prerequisite CRUD with circular-dependency protection, demo curriculum seed data, the `CurriculumBuilder` migration, and connected Tailwind/Headless UI controls.
- Added provider-neutral finance payment intents with idempotent webhook reconciliation, payment transaction status tracking, and auditable scholarship/TES allocations; tuition allocations post as finance ledger credits through the `FinancePaymentIntegrationsScholarshipAllocations` migration.
- Added configurable faculty workload limits with assignment enforcement and an auditable published-grade correction queue with registrar/admin approval or rejection through the `FacultyWorkloadAndGradeCorrections` migration.
- Added registrar-generated official document artifacts with scoped, envelope-wrapped base64 downloads, issuance metadata and idempotent download availability through the `RegistrarDocumentDownloads` migration.
- Added graduation approval requests with eligibility gating, registrar/admin approve/reject decisions, institution-scoped reviewer linkage and connected workspace actions through the `GraduationApprovalWorkflow` migration.
- Added institution-scoped service announcements with draft/publish lifecycle, audience and expiry validation, and connected announcement management in the service desk through the `ServiceAnnouncements` migration.
- Added admin bulk CSV user provisioning with hashed temporary passwords, audit events, MFA enrollment visibility, and an institution-wide mandatory-MFA toggle guarded against unenrolled active accounts through the `AdministrationProvisioningAndMfaPolicy` migration.

## Remaining

Added production startup CORS configuration requirements and a global API-envelope rate limiter; production email delivery and broader audit coverage remain deployment hardening work.
