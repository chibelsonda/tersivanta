# Tersivanta

Tersivanta is a modular higher education management system for Philippine colleges and universities. The repository combines a React/TypeScript/Vite frontend with an ASP.NET Core 10 API, Entity Framework Core and PostgreSQL.

## Run locally

1. Create PostgreSQL database `tersivanta_dev` and copy `backend/appsettings.Development.json.example` to `backend/appsettings.Development.json` with local credentials.
2. Start the API with `dotnet run --project backend/Tersivanta.Api.csproj`.
3. Start the frontend with `npm install && npm run dev`.

Development API startup applies EF migrations and inserts fictional seed data once. Do not use the development seed or default connection string in production.

For the development seed only, sign in with `registrar@northbridge.edu.ph` / `ChangeMe!2026`. Production deployments must disable seed credentials and provide an externally managed identity configuration.

For production, configure `TERSIVANTA_CONNECTION_STRING`, `TERSIVANTA_JWT_SIGNING_KEY`, `TERSIVANTA_ALLOWED_ORIGINS`, `TERSIVANTA_EMAIL_WEBHOOK_URL`, `TERSIVANTA_EMAIL_API_KEY`, `TERSIVANTA_WEB_APP_URL` and, for payment reconciliation, `TERSIVANTA_PAYMENT_WEBHOOK_KEY` outside source control. The identity email webhook receives the selected template, recipient, expiry and action link; it must return a successful HTTP status.

## Verify

- `npm run build`
- `dotnet build backend/Tersivanta.Api.csproj`
- `dotnet ef migrations script 0 InitialFoundation --project backend/Tersivanta.Api.csproj`

The current implementation includes the institutional dashboard, role-aware portals, students, admissions, three-stage enrollment, academics, scheduling, finance, scholarships, faculty/grading, registrar documents, NSTP/graduation, services, reports and administration workflows. Acceptance criteria and deployment hardening notes are tracked in [`docs/FEATURE_MATRIX.md`](docs/FEATURE_MATRIX.md) and [`docs/IMPLEMENTATION_PROGRESS.md`](docs/IMPLEMENTATION_PROGRESS.md).

The frontend uses React Router, TanStack Query, TanStack Table, React Hook Form, Zod, Zustand, Lucide React and Tailwind-compatible custom design tokens. The ASP.NET API remains the source of truth for authentication, authorization, validation, transactions and business rules.
