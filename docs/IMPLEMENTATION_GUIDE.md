# Tersivanta — Full-Stack Higher Education Management System

Act as a senior full-stack software engineer, software architect, database architect, security engineer, and UI/UX engineer.

Your task is to implement a complete, maintainable, secure, scalable, production-oriented Higher Education Management System named **Tersivanta**, designed specifically for higher education institutions in the Philippines.

The system must include a fully functional frontend, backend API, PostgreSQL database, authentication, authorization, academic business logic, financial transactions, reporting, and all required integrations.

Do not build merely a frontend prototype or a collection of generic CRUD pages. Implement actual end-to-end functionality.

---

# 1. Reference projects

Before implementing anything, thoroughly inspect the following existing projects.

## Architecture and implementation reference

`/home/chicote/App/class-pilot`

Use this project as the primary reference for:

- Solution and project structure.
- Frontend and backend architecture.
- Coding conventions and naming conventions.
- Feature-based folder organization.
- Installed packages, plugins, libraries and dependencies.
- Vue and TypeScript implementation patterns.
- ASP.NET Core Web API implementation.
- Entity Framework Core configuration.
- PostgreSQL database integration.
- Database entity conventions.
- Entity relationships and configurations.
- Database migrations and seeders.
- Primary keys and public resource identifiers.
- Authentication and authorization.
- User and permission management.
- API request and response conventions.
- Validation and error handling.
- Dependency injection.
- Middleware.
- Service implementations.
- Logging.
- Security implementations.
- API documentation.
- Pagination, filtering and sorting.
- Frontend state management.
- API clients and interceptors.
- Reusable Vue components.
- Composables.
- Form validation.
- Environment configuration.
- Testing conventions.
- Static analysis and formatting tools.
- Docker and deployment configurations.
- Other implemented features applicable to Tersivanta.

Inspect the actual source code, configuration files, package manifests, project files, database migrations and documentation.

Do not assume which packages or architectural patterns are being used. Discover them from the actual project.

Reuse applicable implementation patterns rather than unnecessarily reinventing existing solutions.

Do not blindly copy unrelated class-scheduling functionality or introduce dependencies that Tersivanta does not need.

## UI and UX reference

`/home/chicote/Downloads/tersivanta-vue`

Use this project as the primary source of truth for the frontend design.

Inspect:

- All Vue components.
- Existing pages and routes.
- Landing page.
- Authentication pages.
- Administrative layout.
- Student portal.
- Faculty portal.
- Applicant portal.
- Sidebar and topbar.
- Workspace headers.
- Right-aligned navigation menus.
- Dropdown navigation.
- Data tables.
- External search and filter controls.
- Forms.
- Dialogs and drawers.
- Enrollment wizard.
- Dashboard charts.
- Color tokens.
- Typography.
- Dark mode.
- Responsive layouts.
- Local images and assets.
- Existing sample data.
- Technical documentation.
- System specifications.
- Database specifications.
- API specifications.
- Business rules.
- Route catalog and workspace map.

Preserve the approved UI design and user experience as closely as possible.

Replace prototype functionality, hardcoded records, simulated transactions, LocalStorage-based business data and compatibility-layer renderers with actual Vue components and backend API integrations.

Do not redesign the application unnecessarily.

## Reference project protection

Both reference projects must be treated as read-only.

Do not modify, delete or overwrite their source files, databases, configuration files or Git repositories.

Implement Tersivanta in the intended destination project or current Tersivanta workspace.

If the current working directory is one of the reference projects, do not overwrite it.

---

# 2. Preliminary architecture audit

Before implementation, create:

`docs/IMPLEMENTATION_PLAN.md`

Document:

1. Discovered Class Pilot architecture.
2. Existing frontend and backend project structure.
3. Installed frontend and backend dependencies and versions.
4. PostgreSQL and Entity Framework Core implementation patterns.
5. Existing authentication and authorization architecture.
6. Reusable implementations.
7. Tersivanta UI components and routes.
8. Required functional modules.
9. Database entity relationships.
10. Proposed API endpoints.
11. Security requirements.
12. Implementation phases.
13. Testing strategy.
14. Identified technical gaps and potential risks.
15. Any justified deviations from the reference architecture.

Also create:

`docs/FEATURE_MATRIX.md`

Map every Tersivanta feature and existing template route to its intended frontend implementation, API endpoint, database entities, permissions and acceptance tests.

Use this matrix to ensure that no essential feature is accidentally omitted.

After completing the audit and plan, proceed with implementation. Do not stop after producing documentation.

---

# 3. Technology stack

Use the actual technology versions and compatible dependencies discovered in Class Pilot wherever appropriate.

## Frontend

- Vue 3.
- TypeScript with strict typing.
- Composition API.
- `<script setup lang="ts">`.
- Vite.
- Tailwind CSS.
- Custom CSS where genuinely necessary.
- Existing Class Pilot routing implementation.
- Existing state management implementation.
- Existing form validation implementation.
- Existing UI component libraries.
- Existing HTTP client and API integration patterns.
- Existing notification and icon libraries.
- Existing testing and static analysis tools.

If Class Pilot already implements a suitable solution for a particular requirement, follow that implementation instead of introducing a competing library.

## Backend

- ASP.NET Core Web API.
- C#.
- Entity Framework Core.
- PostgreSQL.
- Npgsql PostgreSQL provider.
- Dependency injection.
- Asynchronous database operations.
- Existing Class Pilot authentication and authorization patterns.
- Existing validation, middleware and error-handling patterns.
- Existing API documentation conventions.

Use the .NET version and compatible package versions discovered in Class Pilot unless a documented security or compatibility issue requires an upgrade.

## Database

Use PostgreSQL as the primary relational database.

Use Entity Framework Core for database access, entity mapping and migrations.

Follow Class Pilot's database conventions wherever appropriate.

Do not introduce another ORM or database engine without a compelling technical requirement.

---

# 4. Engineering principles

Follow these principles throughout the application:

- SOLID.
- DRY — Don't Repeat Yourself.
- KISS — Keep It Simple.
- YAGNI — You Aren't Gonna Need It.
- Separation of Concerns.
- Single Responsibility Principle.
- Secure by Design.
- Privacy by Design.
- Convention over Configuration where appropriate.
- Least Privilege.
- Fail Fast.
- Defensive Programming.
- Explicit over Implicit.
- Composition over Inheritance where appropriate.
- Consistent and predictable API contracts.

Avoid:

- Overengineering.
- Premature optimization.
- Unnecessary abstractions.
- Excessive design patterns.
- God classes.
- God components.
- Excessively long methods.
- Duplicate business logic.
- Unnecessary inheritance.
- Hardcoded application configuration.
- Magic numbers and strings.
- Unnecessary wrapper services.
- Circular dependencies.
- Generic repository abstractions that merely duplicate Entity Framework Core functionality, unless required by the reference architecture.

Prioritize simplicity, readability, correctness and maintainability.

---

# 5. Project architecture

Follow the actual Class Pilot solution structure as the primary reference.

Maintain clear separation between:

- Presentation.
- Application services.
- Business rules.
- Data access.
- Infrastructure.
- API contracts.
- Validation.
- Authentication.
- Authorization.
- Shared utilities.
- Feature modules.

Use feature-based organization rather than placing all unrelated functionality into large global folders.

The following is a conceptual frontend structure. Adapt it to match Class Pilot's actual conventions.

```text
src/
├── app/
├── assets/
├── components/
├── composables/
├── features/
│   ├── auth/
│   ├── dashboard/
│   ├── admissions/
│   ├── students/
│   ├── academics/
│   ├── curriculum/
│   ├── enrollment/
│   ├── scheduling/
│   ├── faculty/
│   ├── grading/
│   ├── finance/
│   ├── scholarships/
│   ├── registrar/
│   ├── nstp/
│   ├── graduation/
│   ├── student-services/
│   ├── reports/
│   ├── administration/
│   └── portals/
├── layouts/
├── router/
├── services/
├── shared/
├── stores/
├── styles/
├── types/
└── utils/
```

Each feature should contain its own relevant pages, components, API services, types, validation schemas and composables.

Extract functionality into shared modules only when it is genuinely reusable.

Do not impose this conceptual structure if Class Pilot already provides a better established convention.

---

# 6. UI and UX requirements

Follow the existing Tersivanta template faithfully.

## Design system

Retain:

- Deep Indigo & Cool Slate theme.
- Dark midnight slate sidebar.
- Light application theme by default.
- Optional dark mode.
- Darker, readable secondary typography.
- Compact enterprise-grade layouts.
- Consistent button heights.
- Uniform thin borders.
- Minimal shadows.
- Restrained corner rounding.
- Plain line icons.
- Professional data tables.
- Responsive layouts.
- Realistic landing page photography.

Do not introduce:

- Yellow primary buttons.
- Decorative icon badges.
- Thick left borders on cards or active navigation items.
- Excessive gradients.
- Oversized cards.
- Unnecessary statistics panels.
- Multiple nested navigation tab rows.
- Repeated headings and descriptions.
- Repeated decorative images.
- Generic AI-generated-looking dashboard designs.

## Approved workspace layout

Apply the following layout across all applicable pages:

```text
Page heading                    Right-aligned navigation menus
Page description

Search | Filters | Selects       Columns | Export | Create

┌─────────────────────────────────────────────────────────┐
│ Table headings                                          │
├─────────────────────────────────────────────────────────┤
│ Records                                                 │
│                                                         │
├─────────────────────────────────────────────────────────┤
│ Record count                                 Pagination │
└─────────────────────────────────────────────────────────┘
```

Requirements:

- Page heading and description remain on the left.
- Workspace navigation menus align to the upper right.
- Only one visible navigation level.
- Related destinations appear in dropdown menus.
- Direct links are used when a navigation item has one destination.
- Search fields and filter selects remain outside the table container.
- Export and create actions align to the right of the filter toolbar.
- Column visibility and bulk actions remain accessible.
- Table and pagination use an independent bordered container.
- Mobile layouts automatically wrap or collapse controls.
- Pages without navigation menus retain a clean standard layout.

## Reusable components

Implement or reuse shared components for:

- Workspace headers.
- Navigation dropdowns.
- Page actions.
- Data tables.
- Search inputs.
- Select fields.
- Pagination.
- Status indicators.
- Column visibility controls.
- Bulk actions.
- Date pickers.
- Forms.
- Validation messages.
- Dialogs.
- Side drawers.
- Confirmation dialogs.
- Notifications.
- Empty states.
- Loading states.
- Error states.
- File upload controls.
- Document previews.
- Printable documents.

Use Tailwind utility classes wherever practical.

Use custom CSS for complex styling, design tokens, specialized calendars, charts, print layouts and advanced component behavior.

Do not replace working designs with generic third-party component styling.

---

# 7. Institutional architecture

Tersivanta must support:

- Private colleges.
- Private universities.
- State Universities and Colleges (SUCs).
- Local Universities and Colleges (LUCs).
- Community colleges.
- Multi-campus universities.
- Undergraduate and applicable graduate programs.

Support a configurable institutional hierarchy:

```text
Institution
└── Campuses
    └── Colleges
        └── Departments
            └── Academic Programs
                └── Majors / Specializations
                    └── Curriculum Versions
                        └── Year Levels
                            └── Subjects
```

Do not require every institution to have unnecessary organizational levels.

Support different organizational structures through appropriate configuration.

Provide configurable institutional policies for:

- Admission requirements.
- Academic calendars.
- Enrollment periods.
- Grading systems.
- Curriculum requirements.
- Maximum academic units.
- Tuition policies.
- Subsidy eligibility.
- Academic advising.
- Approval workflows.
- Graduation requirements.

Do not create separate applications for public and private institutions.

For multi-institution deployments, enforce institution-level data isolation. For multi-campus institutions, enforce campus-level access restrictions according to authorized scope.

---

# 8. Authentication and authorization

Implement secure authentication following Class Pilot's existing architecture.

Include:

- Login.
- Logout.
- Account registration where permitted.
- Applicant registration.
- Password reset.
- Email verification.
- Secure password handling.
- Session management.
- Account activation and deactivation.
- Authentication expiration.
- Unauthorized access handling.
- Account lockout or appropriate brute-force protection.
- Refresh token handling if required by the reference authentication architecture.

Implement role-based and permission-based access control.

Support configurable roles such as:

- Super Administrator.
- Institution Administrator.
- Campus Administrator.
- Registrar.
- Admission Officer.
- College Dean.
- Department Head.
- Program Coordinator.
- Academic Adviser.
- Faculty Member.
- Scheduler.
- Accounting Personnel.
- Cashier.
- Scholarship Officer.
- Student Services Officer.
- Student.
- Applicant.

Permissions must support appropriate feature, operation, institution, campus and departmental scopes.

Enforce all permissions on the backend.

Frontend route guards and conditional button visibility are usability features, not security boundaries.

Never rely exclusively on frontend authorization.

---

# 9. Institutional dashboard

Implement dashboards using real database queries and aggregated results.

Include relevant metrics for:

- Total students.
- New applicants.
- Admission applications.
- Pending admission reviews.
- Officially enrolled students.
- Pending enrollments.
- Enrollment trends.
- Enrollment by college.
- Enrollment by program.
- Enrollment by year level.
- Available class slots.
- Tuition assessments.
- Collections.
- Outstanding balances.
- Scholarship beneficiaries.
- Pending document requests.
- Academic performance.
- Recent activities.
- Enrollment targets.

Support campus, academic year and semester filters.

Provide role-specific dashboard information instead of exposing all institutional information to every user.

Use compact metrics and meaningful visualizations. Do not create decorative charts using fabricated data.

---

# 10. Admission management

Implement the complete admission lifecycle.

Include:

- Online applications.
- Applicant registration.
- Applicant profiles.
- Philippine address information.
- Learner Reference Number when applicable.
- Previous school information.
- Preferred programs.
- Freshman applications.
- Transferee applications.
- Returning student applications.
- Graduate program applications where applicable.
- Admission requirements.
- Document uploads.
- Document verification.
- Entrance examinations.
- Examination schedules.
- Examination results.
- Interviews.
- Applicant evaluation.
- Admission ranking.
- Program quotas.
- Waiting lists.
- Acceptance and rejection.
- Conditional acceptance.
- Admission results.
- Admission notifications.
- Application history.
- Conversion of accepted applicants into student records.

Support institution-configurable document requirements, including applicable Philippine documents such as PSA birth certificates, SF9, SF10, TOR, Good Moral Character certificates and transfer credentials.

Prevent duplicate student creation when an accepted applicant is converted into a student.

---

# 11. Student information system

Implement a comprehensive student information system.

Include:

- Student directory.
- Unique student numbers.
- Personal information.
- Contact information.
- Philippine addresses.
- Guardian information.
- Emergency contacts.
- Previous education.
- Admission records.
- Program and curriculum assignments.
- Academic history.
- Enrollment history.
- Financial history.
- Scholarships.
- Student documents.
- Student holds.
- Leave of absence.
- Student status history.
- Returning student processing.
- Program shifting.
- Campus transfers.
- Subject crediting.
- Academic evaluation.
- Academic standing.
- Curriculum progress.
- Graduation status.

Implement a student 360-degree profile.

Allow authorized personnel to access the student's relevant records from one consolidated workspace.

Support regular, irregular, transferee, returning, shifting, cross-enrolled and graduating students.

Preserve historical student records when changing programs, campuses or curricula.

---

# 12. Academic management

Implement:

- Campuses.
- Colleges.
- Departments.
- Academic programs.
- Majors and specializations.
- Degree classifications.
- Year levels.
- Academic years.
- Semesters.
- Trimesters where applicable.
- Midyear terms.
- Academic calendars.
- Enrollment periods.
- Academic events.
- Program requirements.
- Program quotas.
- Academic policies.

Support activation, deactivation and appropriate historical record retention.

Prevent deletion of academic structures that are referenced by historical academic or financial transactions.

---

# 13. Curriculum and subject management

Implement:

- Subject catalog.
- Subject codes.
- Subject descriptions.
- Lecture units.
- Laboratory units.
- Contact hours.
- Curriculum builder.
- Curriculum versions.
- Year-level subject arrangements.
- Semester subject arrangements.
- Prerequisites.
- Corequisites.
- Electives.
- Elective groups.
- Subject equivalencies.
- Subject substitutions.
- Credited subjects.
- Transferee evaluation.
- Curriculum comparison.
- Student curriculum progress.

Prevent circular prerequisite dependencies.

Validate prerequisite and corequisite relationships.

Preserve previous curriculum versions for existing students.

Do not automatically change historical student curriculum assignments when a curriculum is revised.

Allow subject substitutions and crediting only through authorized and auditable workflows.

---

# 14. Class scheduling

Implement:

- Class sections.
- Block sections.
- Class offerings.
- Subject offerings.
- Room management.
- Room capacities.
- Faculty assignments.
- Teaching schedules.
- Weekly timetables.
- Campus-specific schedules.
- Laboratory requirements.
- Schedule conflict detection.
- Class capacity management.
- Available slots.
- Waitlisting.
- Faculty availability.
- Student schedule views.
- Faculty schedule views.
- Printable class schedules.

Validate:

- Faculty schedule conflicts.
- Student schedule conflicts.
- Room schedule conflicts.
- Class capacity.
- Room capacity.
- Applicable campus restrictions.
- Subject offering availability.

Reuse applicable scheduling implementations from Class Pilot.

Keep manual scheduling functional. Introduce automated scheduling only where appropriate and supported by the reference architecture.

Do not allow generated schedules to bypass conflict validation.

---

# 15. Enrollment management

Implement a complete enrollment engine.

Preserve the approved three-stage enrollment interface.

## Stage 1 — Student and eligibility

- Select the student.
- Identify applicable academic year and semester.
- Load assigned program and curriculum.
- Determine student classification.
- Check academic standing.
- Check student holds.
- Verify previous academic records.
- Check prerequisite eligibility.
- Identify recommended subjects.
- Evaluate applicable subsidy eligibility.

## Stage 2 — Subjects and schedule

- Recommend eligible subjects.
- Support regular block-section enrollment.
- Support irregular individual subject selection.
- Select available class offerings.
- Validate prerequisites and corequisites.
- Detect conflicting schedules.
- Validate maximum allowable units.
- Check class capacities.
- Support authorized academic exceptions.
- Calculate preliminary tuition and fees.
- Display live assessment summary.

## Stage 3 — Review and submit

- Review student details.
- Review selected subjects.
- Review academic units.
- Review schedule.
- Review applicable fees.
- Apply authorized scholarships or subsidies.
- Determine financial clearance requirements.
- Submit the enrollment.
- Route it to required approval stages.
- Confirm enrollment after satisfying applicable requirements.
- Generate the Certificate of Registration.

Also implement:

- Pre-enrollment.
- Academic advising.
- Pending enrollment applications.
- Enrollment approval.
- Enrollment rejection.
- Enrollment cancellation.
- Enrollment history.
- Adding subjects.
- Dropping subjects.
- Changing sections.
- Subject withdrawal.
- Overloading requests.
- Prerequisite exceptions.
- Late enrollment.
- Waitlisting.
- Cross-enrollment.
- Enrollment amendments.
- Reassessment.
- Printable COR.

Use explicit enrollment states and validated state transitions.

Prevent:

- Duplicate enrollment for the same student and term.
- Duplicate subject registration.
- Invalid subject combinations.
- Unauthorized academic exceptions.
- Overbooking class capacities.
- Unauthorized enrollment confirmation.
- Inconsistent tuition assessments.

All critical validation must be repeated on the backend.

Use database transactions and appropriate concurrency controls when confirming enrollment and reserving class slots.

Make repeated submissions safe through appropriate idempotency and database constraints.

---

# 16. Faculty management

Implement:

- Faculty directory.
- Faculty profiles.
- Employment classifications relevant to academics.
- Department assignments.
- Academic specializations.
- Subject qualifications.
- Faculty availability.
- Teaching loads.
- Class assignments.
- Faculty schedules.
- Class lists.
- Academic advising assignments.
- Faculty portal.

Keep faculty management focused on academic operations.

Do not unnecessarily expand the module into a complete HR or payroll system.

---

# 17. Grading management

Implement:

- Configurable grading systems.
- Grade encoding.
- Gradebook.
- Grade computation.
- Assessment components where applicable.
- Draft grades.
- Grade submission.
- Grade review.
- Grade approval.
- Grade publication.
- Grade corrections.
- Grade revision history.
- Incomplete grades.
- INC completion.
- Failed subjects.
- Withdrawn subjects.
- General Weighted Average calculations.
- Academic standing.
- Student grade reports.
- Academic history.

Ensure that grading scales and computation rules are configurable.

Support institution-specific grading conventions rather than assuming every institution uses identical numerical grading scales.

Only authorized personnel may encode, review, approve or correct grades.

Published grades must not be silently overwritten.

Require appropriate approval, reasons and audit history for grade corrections.

Students must only see grades that have been officially released to them.

---

# 18. Tuition and financial management

Implement a reliable student financial management module.

Include:

- Tuition fee configuration.
- Per-unit tuition.
- Fixed tuition where applicable.
- Laboratory fees.
- Miscellaneous fees.
- Other authorized fees.
- Fee schedules.
- Program-specific fee structures.
- Academic term fee structures.
- Student assessments.
- Tuition calculations.
- Discounts.
- Scholarships.
- Subsidies.
- Installment plans.
- Payment schedules.
- Outstanding balances.
- Student ledgers.
- Financial clearance.
- Cashiering.
- Payment recording.
- Receipt or applicable transaction document generation.
- Payment history.
- Payment verification.
- Financial adjustments.
- Refunds.
- Reversals.
- Reassessment after enrollment changes.
- Daily collection reports.
- Cashier transaction summaries.
- Financial reconciliation.

Support configurable payment methods such as cash, bank transfer, GCash, Maya and other authorized channels.

Do not simulate a successful online payment.

For payment gateway integrations, use approved provider APIs, secure server-side processing, verified webhooks and idempotent transaction handling.

If provider credentials are unavailable, document the configuration requirement and provide a clearly identified sandbox integration.

## Financial correctness

- Use appropriate decimal types for monetary values.
- Define consistent precision and rounding policies.
- Never use floating-point types for authoritative financial calculations.
- Calculate authoritative fees on the backend.
- Preserve assessed fee snapshots.
- Maintain auditable financial transaction history.
- Use database transactions for financial operations.
- Prevent duplicate payments.
- Prevent unauthorized refunds.
- Prevent negative or inconsistent balances.
- Do not delete completed financial transactions.
- Correct posted transactions through authorized adjustments or reversals.
- Never trust financial totals submitted by the frontend.

The student ledger must reconcile assessments, payments, credits, subsidies, refunds and reversals accurately.

---

# 19. Scholarships and government subsidies

Implement:

- Scholarship programs.
- Scholarship applications.
- Scholarship requirements.
- Eligibility evaluation.
- Scholarship approvals.
- Scholarship beneficiaries.
- Scholarship allocations.
- Tuition discounts.
- Subsidy allocations.
- Scholarship renewals.
- Scholarship history.
- Scholarship reporting.

Support configurable Philippine higher education assistance programs, including:

- Free Higher Education under applicable policies.
- Tertiary Education Subsidy (TES).
- Tulong Dunong Program.
- Institutional scholarships.
- Academic scholarships.
- External scholarships.

Support eligible SUC and LUC students according to applicable institutional and government policies.

Do not assume every student in a public institution automatically qualifies for free tuition or every available subsidy.

Do not hardcode unverified government eligibility rules.

Make policy versions, eligibility requirements and covered fees configurable and auditable.

Prevent duplicate subsidy application or improper overlapping benefits.

Distinguish student eligibility, approved benefits, allocations and actual disbursement or crediting.

---

# 20. Registrar and academic records

Implement:

- Official student records.
- Academic history.
- Enrollment records.
- Grade records.
- Transcript of Records.
- Certificate of Registration.
- Certificate of Enrollment.
- Certificate of Grades.
- Certifications.
- Document requests.
- Document verification.
- Document approval.
- Document release tracking.
- Document history.
- Academic record corrections.
- Transfer credentials.
- Graduation records.

Provide printable and downloadable documents using reusable templates.

Support institution branding, authorized signatories and appropriate document numbering.

Clearly distinguish draft documents from officially approved or released documents.

Do not claim that generated documents meet all official requirements until their templates and issuance procedures have been validated by the institution.

---

# 21. NSTP management

Implement:

- NSTP components.
- ROTC.
- CWTS.
- LTS.
- NSTP class assignments.
- Student participation records.
- NSTP grades.
- NSTP completion records.
- Applicable exemptions and credited completion.
- NSTP reports.

Integrate NSTP with curriculum requirements and graduation evaluation.

---

# 22. Graduation management

Implement:

- Graduation applications.
- Curriculum completion evaluation.
- Required subject verification.
- Required unit verification.
- Outstanding academic requirements.
- NSTP completion.
- Financial clearance.
- Institutional clearance.
- Graduation eligibility.
- Candidate lists.
- Academic honors evaluation.
- Graduation batches.
- Approval workflows.
- Graduate records.
- Graduation reports.

Support configurable academic honors and Latin honors policies.

Do not assume identical honors requirements for all institutions.

Preserve the evaluation results, applicable policies and approval history.

---

# 23. Student services

Implement:

- Student clearance requests.
- Departmental clearance approvals.
- Financial clearance.
- Academic clearance.
- Institutional clearance.
- Student service requests.
- Request tracking.
- Student holds.
- Announcements.
- Notifications.
- Communication history.

Allow authorized offices to process their assigned clearance requirements.

Do not allow a user to approve clearance requirements outside their authorized scope.

Integrate clearance status with applicable enrollment, registrar and graduation workflows.

---

# 24. Reporting and analytics

Implement a centralized report center.

Include:

- Enrollment reports.
- Admission reports.
- Applicant statistics.
- Student demographic reports.
- Student master lists.
- Program enrollment reports.
- Campus enrollment reports.
- Enrollment by year level.
- Faculty teaching loads.
- Class schedules.
- Class lists.
- Grade reports.
- Academic performance.
- Tuition assessments.
- Collection reports.
- Outstanding balances.
- Scholarship reports.
- Subsidy beneficiary reports.
- Graduation reports.
- NSTP reports.
- Clearance reports.
- Audit reports.
- Configurable CHED-related reports.

Support:

- Academic year filtering.
- Semester filtering.
- Campus filtering.
- College and department filtering.
- Program filtering.
- Date ranges.
- CSV export.
- Excel export.
- PDF or print output where applicable.

Use the export libraries and conventions already implemented in Class Pilot where appropriate.

Validate official government reporting formats against authoritative current requirements before labeling any report as officially compliant.

Apply the same authorization and institutional scope to report exports as to ordinary API queries.

---

# 25. System administration

Implement:

- Institution configuration.
- Campus management.
- User management.
- Role management.
- Permission management.
- Role-permission assignments.
- Scoped user assignments.
- Institution branding.
- System settings.
- Academic settings.
- Feature configuration.
- Notification settings.
- Approval workflow configuration.
- Audit logs.
- Import history.
- System activity history.
- Account security controls.

Provide institution-specific configuration for public and private higher education operations.

Prefer simple, explicit configuration over building an unnecessarily complicated generic workflow engine.

Restrict sensitive administration operations to authorized users.

---

# 26. User portals

Implement the following complete portals.

## Administrative portal

Provide role-specific access to authorized institutional operations.

## Student portal

Include:

- Student dashboard.
- Personal profile.
- Self-enrollment where permitted.
- Recommended subjects.
- Enrollment status.
- Class schedules.
- Grades.
- Curriculum progress.
- Tuition assessment.
- Student ledger.
- Payment history.
- Scholarships.
- Document requests.
- Clearances.
- Announcements.
- Notifications.
- Printable registration documents.

## Faculty portal

Include:

- Faculty dashboard.
- Assigned classes.
- Teaching loads.
- Teaching schedules.
- Class lists.
- Grade encoding.
- Grade submissions.
- Advising.
- Student evaluation where authorized.
- Announcements.

## Applicant portal

Include:

- Account registration.
- Admission application.
- Required documents.
- Document uploads.
- Examination schedules.
- Interview schedules.
- Application status.
- Admission decisions.
- Notifications.

Each portal must access actual backend data.

Do not use simulated role switching as production authentication.

---

# 27. Database design

Design a properly normalized PostgreSQL relational database.

Use appropriate:

- Primary keys.
- Foreign keys.
- Unique constraints.
- Check constraints.
- Required fields.
- Data types.
- Numeric precision.
- Composite indexes.
- Query indexes.
- Referential integrity.
- Concurrency controls.
- Historical records.
- Audit information.

Follow Class Pilot's entity naming and configuration conventions.

## Identifiers

Prefer UUIDs for public API resource identifiers.

If Class Pilot uses internal integer primary keys with separate UUID public identifiers, follow that established convention.

If it uses UUID primary keys directly, maintain that pattern where appropriate.

Do not expose sequential internal database identifiers unnecessarily.

## Audit fields

Use consistent audit fields appropriate to the entity, following the reference conventions.

Examples include:

- CreatedAt.
- CreatedBy.
- UpdatedAt.
- UpdatedBy.
- DeletedAt.
- DeletedBy.
- Version or concurrency token.

Store authoritative timestamps consistently, preferably in UTC, and display Philippine local time where appropriate.

Use soft deletion only where it is appropriate.

Do not universally apply soft deletion to all entities.

Financial transactions, published grades, academic history and audit events require appropriate historical retention and correction mechanisms.

## Entity Framework Core

Use:

- Appropriate entity configurations.
- Explicit relationship mappings.
- Database migrations.
- Transactional operations.
- Projection-based queries.
- Async database operations.
- Appropriate tracking behavior.
- Efficient query composition.
- Cancellation tokens where supported.

Avoid:

- N+1 query problems.
- Unnecessary eager loading.
- Loading entire tables into memory.
- Unbounded queries.
- Unnecessary database round trips.
- Serializing Entity Framework navigation graphs directly into API responses.

Create a documented database relationship diagram and data dictionary.

---

# 28. API design

Implement consistent RESTful API endpoints.

Follow Class Pilot's existing API conventions.

Use:

- Request DTOs.
- Response DTOs.
- Typed request contracts.
- Server-side validation.
- Consistent HTTP status codes.
- Consistent error responses.
- Appropriate authorization policies.
- Pagination.
- Search.
- Filtering.
- Sorting.
- Cancellation tokens.
- API documentation.
- File upload endpoints.
- Download endpoints.
- Auditable operation endpoints.

Do not directly expose database entities as API response contracts.

Use explicit business operation endpoints for sensitive workflow transitions.

Conceptual examples:

```text
POST /api/admissions/{id}/approve
POST /api/admissions/{id}/reject

POST /api/enrollments
POST /api/enrollments/{id}/validate
POST /api/enrollments/{id}/submit
POST /api/enrollments/{id}/approve
POST /api/enrollments/{id}/confirm
POST /api/enrollments/{id}/cancel

POST /api/grades/{id}/submit
POST /api/grades/{id}/approve
POST /api/grades/{id}/publish

POST /api/payments
POST /api/payments/{id}/reverse
POST /api/payments/{id}/refund
```

Adapt actual endpoint names and versioning to Class Pilot's conventions.

Prevent mass assignment of unauthorized fields.

Apply bounded pagination to collection endpoints.

Allowlist sortable and filterable properties.

Validate request identifiers and scoped resource ownership on every protected endpoint.

---

# 29. Transactions and concurrency

Implement appropriate transactional and concurrency controls for critical operations.

Handle scenarios such as:

- Two students attempting to claim the final available class slot.
- Two employees editing the same student record.
- Duplicate enrollment submissions.
- Concurrent payment requests.
- Duplicate payment webhooks.
- Concurrent grade modifications.
- Multiple administrators approving the same request.

Use suitable combinations of:

- Entity Framework Core optimistic concurrency.
- Version or concurrency tokens.
- PostgreSQL unique constraints.
- Atomic conditional database updates.
- Database transactions.
- Row locking where justified.
- Idempotency keys.
- Conflict responses.
- Safe retry handling.

Never rely on frontend button disabling as the only protection against duplicate transactions.

Return meaningful conflict responses and allow users to reload current data when appropriate.

---

# 30. Security and data privacy

Implement security throughout the frontend, backend and database layers.

Address:

- Broken access control.
- IDOR vulnerabilities.
- SQL injection.
- Cross-site scripting.
- Cross-site request forgery where applicable.
- Authentication bypass.
- Privilege escalation.
- Mass assignment.
- Sensitive information exposure.
- Malicious file uploads.
- Excessive API requests.
- Unauthorized exports.
- Institution and campus data leakage.

Follow applicable Philippine data privacy requirements, including consideration of the Data Privacy Act of 2012.

Implement appropriate controls for:

- Personal data protection.
- Academic record confidentiality.
- Access logging.
- Data retention.
- Data subject requests.
- Authorized disclosure.
- Secure document storage.
- Secure configuration management.
- Data minimization.

Use the appropriate secure authentication storage and transport mechanisms for the actual Class Pilot architecture.

Never commit:

- Database credentials.
- JWT signing secrets.
- Email credentials.
- Payment gateway credentials.
- API keys.
- Production connection strings.
- Private certificates.

Provide safe example environment configuration files.

Do not log passwords, authentication tokens or unnecessary sensitive student information.

Ensure sensitive documents cannot be accessed through predictable public URLs.

Do not claim legal or regulatory compliance solely because technical controls have been implemented.

---

# 31. File and document management

Follow applicable Class Pilot storage patterns.

Implement:

- Secure file uploads.
- File metadata.
- Document categories.
- Document ownership.
- File type validation.
- File size restrictions.
- Safe file naming.
- Authorized downloads.
- Document previews.
- Secure deletion or retention policies.
- Storage abstraction where appropriate.

Do not expose private student documents as unrestricted public static files.

Prevent path traversal and executable file uploads.

Validate content rather than trusting the filename extension alone.

---

# 32. Notifications and email

Reuse applicable Class Pilot notification and email implementations.

Support notifications for:

- Account verification.
- Password recovery.
- Admission status changes.
- Enrollment submission.
- Enrollment approval.
- Enrollment confirmation.
- Payment confirmation.
- Grade publication.
- Scholarship approval.
- Document request updates.
- Clearance updates.
- Institutional announcements.

Support appropriate in-app notifications and email delivery.

Do not block critical database transactions unnecessarily while sending external notifications.

Use reliable background processing or transactional delivery patterns when justified by the existing architecture.

Avoid duplicate notifications during retries.

---

# 33. Import and export

Implement appropriate CSV and Excel imports for:

- Student records.
- Faculty records.
- Colleges and departments.
- Academic programs.
- Subjects.
- Curricula.
- Class offerings.
- Fee structures.
- Other authorized institutional data.

Provide:

- File validation.
- Preview before import.
- Row-level validation errors.
- Duplicate detection.
- Transaction handling.
- Import summaries.
- Import history.
- Appropriate rollback or documented partial-import behavior.

Never silently overwrite existing institutional records during imports.

Ensure exports handle potentially dangerous spreadsheet formula values safely.

---

# 34. Frontend API integration

Replace all prototype data with actual API requests.

Implement:

- Typed API services.
- Reusable API clients.
- Authentication handling.
- Request cancellation.
- Loading indicators.
- Error handling.
- Field-level validation.
- Empty states.
- Server-side pagination.
- Server-side search.
- Server-side filtering.
- Server-side sorting.
- Refresh and synchronization after mutations.

Follow existing Class Pilot API integration and state management patterns.

Do not introduce unnecessary global state.

Keep local component state local unless sharing is genuinely required.

Do not use LocalStorage as the authoritative database for academic, enrollment or financial transactions.

LocalStorage may be used appropriately for non-sensitive preferences such as theme, column visibility and sidebar state.

---

# 35. Code quality and formatting

Follow Class Pilot's actual coding conventions.

Ensure:

- Proper indentation.
- Consistent naming.
- Readable methods and functions.
- Strict TypeScript typing.
- No unnecessary `any` types.
- Appropriate C# nullable reference type handling.
- Consistent import ordering.
- Properly formatted Vue templates.
- Readable Tailwind class usage.
- Meaningful comments only where needed.
- Consistent error handling.
- Removal of unused imports.
- Removal of dead code.
- Removal of obsolete prototype implementations after migration.

Use existing formatting and static analysis tools.

Where applicable, configure or reuse:

- ESLint.
- Prettier.
- TypeScript checking.
- Vue type checking.
- EditorConfig.
- .NET analyzers.
- `dotnet format`.

Resolve actual warnings and errors rather than suppressing them without justification.

Do not introduce additional linting or formatting tools if the reference project already has suitable alternatives.

---

# 36. Testing

Use the testing frameworks and conventions discovered in Class Pilot.

Implement appropriate:

- Unit tests.
- Integration tests.
- API tests.
- Database integration tests.
- Frontend component tests.
- End-to-end tests.
- Authorization tests.
- Multi-institution isolation tests.
- Campus scope tests.
- Concurrency tests.
- Financial correctness tests.
- Regression tests.

Test critical business workflows, not only basic CRUD operations.

Required scenarios include:

- Accepted applicant conversion into a student.
- Regular student enrollment.
- Irregular student enrollment.
- Transferee subject crediting.
- Prerequisite rejection.
- Corequisite validation.
- Schedule conflict detection.
- Class capacity enforcement.
- Concurrent last-slot enrollment.
- Duplicate enrollment prevention.
- Adding and dropping subjects.
- Tuition reassessment.
- Subsidy eligibility and crediting.
- Payment recording.
- Duplicate payment prevention.
- Payment reversal.
- Ledger reconciliation.
- Grade submission and publication.
- Unauthorized grade modification.
- Graduation eligibility.
- Cross-campus unauthorized access.
- Cross-institution data leakage prevention.

Use real PostgreSQL integration testing for database-sensitive behavior when practical.

Do not rely exclusively on an in-memory database for testing PostgreSQL constraints, transactions or concurrency.

---

# 37. Performance and scalability

Design the application for small colleges through large multi-campus universities.

Implement:

- Efficient database indexes.
- Server-side pagination.
- Optimized database queries.
- Appropriate query projections.
- Bounded API responses.
- Efficient report generation.
- Appropriate caching.
- Lazy-loaded frontend routes.
- Debounced search.
- Efficient Vue rendering.
- Background processing for expensive operations where justified.

Avoid premature microservices.

Prefer a modular monolithic architecture unless Class Pilot or actual system requirements justify another approach.

Keep module boundaries clear so future scaling or service extraction remains possible.

Do not introduce Redis, message brokers, distributed systems or other infrastructure solely because they are commonly used in enterprise applications.

Measure performance before introducing complex optimizations.

---

# 38. Implementation phases

Implement the system incrementally in dependency order.

## Phase 1 — Foundation

- Reference project audit.
- Solution initialization.
- Frontend and backend architecture.
- PostgreSQL integration.
- Entity Framework Core.
- Authentication.
- Authorization.
- Shared UI components.
- Environment configuration.

## Phase 2 — Institutional and academic configuration

- Institutions.
- Campuses.
- Colleges.
- Departments.
- Programs.
- Academic years.
- Semesters.
- Subjects.
- Curricula.
- Academic policies.

## Phase 3 — Admissions and students

- Applicant portal.
- Applications.
- Document verification.
- Admission evaluation.
- Student records.
- Student profiles.
- Academic history.

## Phase 4 — Faculty and scheduling

- Faculty management.
- Teaching loads.
- Rooms.
- Sections.
- Subject offerings.
- Timetables.
- Schedule validation.

## Phase 5 — Financial and scholarship foundation

- Fee structures.
- Student assessment engine.
- Scholarship configuration.
- Subsidy eligibility.
- Student financial ledgers.

## Phase 6 — Enrollment

- Student eligibility.
- Subject recommendations.
- Subject selection.
- Scheduling validation.
- Live assessment.
- Enrollment approval.
- Enrollment confirmation.
- Enrollment changes.
- COR generation.

## Phase 7 — Cashiering and finance

- Payments.
- Installments.
- Financial clearance.
- Adjustments.
- Refunds.
- Reversals.
- Reconciliation.
- Financial reports.

## Phase 8 — Grading and registrar

- Gradebook.
- Grade submission.
- Grade approval.
- Grade publication.
- Grade corrections.
- Academic records.
- Document generation.

## Phase 9 — Student services and graduation

- NSTP.
- Clearances.
- Student requests.
- Graduation evaluation.
- Graduation records.

## Phase 10 — Portals, reporting and administration

- Complete all user portals.
- Reports.
- Dashboards.
- Notifications.
- Imports.
- Exports.
- Audit logs.
- Remaining institutional configurations.

## Phase 11 — Final hardening

- Security review.
- Performance review.
- Accessibility review.
- Responsive UI review.
- Database migration verification.
- Automated testing.
- End-to-end testing.
- Code formatting.
- Production build verification.
- Deployment documentation.

At the end of every phase:

1. Run relevant builds and tests.
2. Fix identified issues.
3. Update the feature matrix.
4. Update implementation progress.
5. Document justified architectural decisions.
6. Verify that existing working functionality has not regressed.

---

# 39. Documentation

Maintain the following documentation or equivalent files according to the reference project conventions:

```text
docs/
├── IMPLEMENTATION_PLAN.md
├── IMPLEMENTATION_PROGRESS.md
├── FEATURE_MATRIX.md
├── SYSTEM_SPECIFICATIONS.md
├── ARCHITECTURE.md
├── DATABASE_SCHEMA.md
├── API_SPECIFICATIONS.md
├── BUSINESS_RULES.md
├── USER_ROLES_AND_PERMISSIONS.md
├── ENROLLMENT_WORKFLOW.md
├── FINANCIAL_WORKFLOW.md
├── SECURITY.md
├── TESTING.md
├── DEPLOYMENT.md
└── DEVELOPMENT_GUIDE.md
```

Keep documentation synchronized with actual implemented behavior.

Do not document unimplemented features as completed.

Include setup instructions for development, PostgreSQL, database migrations, configuration, seeding, testing and production builds.

---

# 40. Database seeding

Create realistic development and demonstration data appropriate for Philippine higher education institutions.

Include:

- Sample institutions.
- Multiple campuses.
- Colleges.
- Departments.
- Academic programs.
- Curriculum versions.
- Subjects.
- Faculty.
- Students.
- Applicants.
- Academic calendars.
- Class offerings.
- Enrollments.
- Fee structures.
- Scholarships.
- Financial records.
- Grade records.
- User roles and permissions.

Use fictional personal information.

Separate demonstration data from production reference data.

Do not automatically create demonstration accounts or insecure default credentials in production.

Ensure seed operations are repeatable and do not create duplicate records.

---

# 41. Build and deployment

Follow the actual deployment and environment configuration conventions from Class Pilot.

Ensure:

- Frontend development build works.
- Frontend production build works.
- TypeScript type checking passes.
- Backend compilation passes.
- Backend tests pass.
- Frontend tests pass.
- Database migrations succeed against an appropriate test database.
- Seed operations work.
- API documentation works.
- Environment-specific configurations are supported.
- Production secrets are externally configured.
- Deployment instructions are documented.

Reuse Docker and CI/CD configurations where applicable.

Do not execute destructive migrations against production or reference databases.

Do not deploy to production without explicit authorization.

Do not claim successful verification for commands that were not actually executed.

---

# 42. Definition of done

A feature is considered complete only when applicable requirements are satisfied:

- Database schema implemented.
- Entity relationships configured.
- Migration created and verified.
- Business logic implemented.
- Backend validation implemented.
- Authorization enforced.
- API endpoint implemented.
- Frontend interface implemented.
- Actual API integration completed.
- Loading and empty states implemented.
- Validation and error states implemented.
- Responsive behavior verified.
- Security considerations addressed.
- Relevant automated tests written and passed.
- Documentation updated.
- Feature matrix updated.

A visually complete page with mock data does not qualify as a completed feature.

An API endpoint without a corresponding functional user interface does not qualify as a completed user-facing feature.

---

# 43. Execution instructions

Begin by inspecting both reference projects.

Determine the actual architecture, installed dependencies, coding conventions, database implementation and reusable functionality.

Create the implementation plan and feature matrix.

Then proceed with the actual implementation.

Do not stop after generating a project skeleton.

Do not stop after completing the dashboard.

Do not leave essential functionality as placeholder components, TODO comments, dummy API responses or non-functional buttons.

Do not create unnecessary pages if related operations can be consolidated into existing workspaces, drawers or dialogs.

Preserve the simplicity and compactness of the approved Tersivanta design.

Make reasonable technical decisions based on the reference projects without repeatedly asking for confirmation.

Ask for clarification only when an essential external dependency, irreversible operation or unresolved business requirement prevents safe implementation.

If a task is too large for one execution context, complete a coherent implementation phase, update `docs/IMPLEMENTATION_PROGRESS.md`, and record the exact remaining work so the next session can continue without repeating completed tasks.

For unavailable third-party credentials or institution-specific policies, implement the appropriate configurable integration boundary and clearly document what remains unverified.

Never fabricate test results or claim functionality is complete when it is not.

---

# Final objective

Deliver Tersivanta as a complete, secure, maintainable Higher Education Management System for Philippine colleges, universities, SUCs and LUCs.

The application must combine:

- The proven engineering architecture and implementation conventions of Class Pilot.
- The approved premium enterprise UI of Tersivanta.
- Vue 3 and TypeScript.
- Tailwind-first styling with custom CSS where necessary.
- ASP.NET Core Web API.
- PostgreSQL.
- Entity Framework Core.
- Secure authentication and authorization.
- Reliable academic and financial business logic.
- Configurable institutional policies.
- Comprehensive testing.
- Clean, readable and maintainable source code.

Prioritize correctness, security, simplicity, usability and maintainability over unnecessary complexity.

Start the implementation now.