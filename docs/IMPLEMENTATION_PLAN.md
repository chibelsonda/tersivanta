# Tersivanta implementation plan

## Audit summary

Class Pilot is a .NET 10 ASP.NET Core modular monolith. It uses feature folders, EF Core 10 with Npgsql, internal database identity plus public UUIDs, JWT bearer authentication, scoped tenant access, FluentValidation, JSON logging, centralized exception handling, health checks, and REST controllers returning explicit API contracts. Its frontend conventions were carried into this React migration through strict TypeScript, Vite, TanStack Query, Headless UI-compatible patterns, Tailwind, Lucide icons, Zod/React Hook Form and route-level composition. The most reusable patterns are the feature folder layout, `AppDbContext` plus explicit configurations, `BaseApiController`, `ApiResponse`/`PagedResponse`, JWT settings, scoped authorization, query projections, and route-level lazy loading.

The reference Tersivanta React project is the visual source for the approved deep-indigo/cool-slate theme, responsive shell, landing and authentication experiences, right-aligned workspace navigation, compact enterprise tables, enrollment wizard, record/profile views, and route composition. Its legacy browser bridge is not carried into the API-backed production implementation.

## Target architecture

Tersivanta is a modular monolith with React/TypeScript on the client and ASP.NET Core/EF Core/PostgreSQL on the server. The frontend uses React Router, TanStack Query, TanStack Table, React Hook Form, Zod, Zustand, Lucide React and Tailwind-compatible custom CSS. Current vertical slices cover institutional context, dashboard aggregation, admissions, student directory, enrollment draft/confirmation, academics, scheduling, grading, finance and scholarships. Additional modules extend the same boundaries: registrar, NSTP, graduation, services, reports and administration.

## Dependencies and versions

| Layer | Baseline |
| --- | --- |
| Runtime | Node 22, .NET 10 |
| Frontend | React 18, Vite 7, TypeScript 5.9, Tailwind 3.4, React Router, Zustand, TanStack Query/Table, React Hook Form, Zod, Headless UI, Lucide React |
| Backend | ASP.NET Core 10, EF Core 10, Npgsql 10, FluentValidation 12, JWT bearer, Swashbuckle |
| Database | PostgreSQL 16+ recommended |
| Tests | ESLint, Prettier, Vitest, Playwright, xUnit and PostgreSQL integration tests |

## Security and data boundaries

All authoritative reads and writes are server-side. Resource paths use public UUIDs, API contracts are DTOs, collection endpoints are bounded and scope-filtered, and sensitive commands use explicit operation endpoints. Financial and enrollment commands use decimal amounts, database constraints, transactions and idempotency keys. Private files are metadata-backed and must be served by authorized endpoints rather than public static URLs. Production deployments must configure secrets externally, HTTPS, rate limits, retention and privacy procedures.

## Phases

1. Foundation: solution, API conventions, auth boundary, database context, design system and routing.
2. Institution and academics: institutions, campuses, colleges, departments, programs, terms, subjects and curricula.
3. Admissions and students: applicant lifecycle, documents, decisions, conversion and student 360.
4. Scheduling and enrollment: offerings, conflict/capacity validation, three-stage enrollment, COR.
5. Finance and scholarships: assessments, ledger, payments, aid policies and reconciliation.
6. Faculty, grading and registrar: loads, grade workflow, academic records and documents.
7. Services and graduation: NSTP, clearances, requests, graduation evaluation and honors.
8. Reporting and hardening: exports, audit, imports, privacy/accessibility/security, load and deployment testing.

## Testing strategy

Unit tests cover policy and state transitions. API integration tests use PostgreSQL for constraints, transactions and concurrency. Frontend tests cover route guards, workspace controls, forms and empty/error states. Playwright tests cover the critical admission-to-student, enrollment, payment and grade-release flows. Multi-institution and campus scope tests are mandatory before production.

## Risks and deviations

Institution-specific CHED formats, fee rules, grading schemes and government subsidy eligibility must be supplied and validated by each institution; they are configurable rather than hardcoded. Payment gateways and email providers need credentials and verified webhook contracts. This repository starts with a coherent foundation and first vertical slice; the progress file tracks the remaining production work. No reference repository is modified.
