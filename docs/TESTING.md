# Testing

## Frontend

Run the frontend checks from the repository root:

~~~bash
npm test
npm run typecheck
npm run lint
npm run format:check
npm run build
~~~

## Backend

The backend test project is located at backend/tests/Tersivanta.Api.Tests.
Run its host-level API contract tests without a database:

~~~bash
dotnet test backend/tests/Tersivanta.Api.Tests/Tersivanta.Api.Tests.csproj
~~~

The PostgreSQL integration test uses `backend/appsettings.Testing.json` when
that local, ignored file exists. Do not point it at a development or
production database because the test applies migrations and runs the demo
seeder. An environment variable can be used instead:

~~~bash
export TERSIVANTA_TEST_CONNECTION_STRING='Host=localhost;Port=5432;Database=tersivanta_test;Username=postgres;Password=replace-me'
dotnet test backend/tests/Tersivanta.Api.Tests/Tersivanta.Api.Tests.csproj
~~~

The PostgreSQL account needs permission to create and drop a temporary
schema in the dedicated test database. Workflow tests isolate their data
in a schema per test. The separate migration and demo-seed test uses
the database's configured default schema.

The API suite covers the health endpoint, unauthorized and validation
envelopes, migration and demo seeding, approved enrollment confirmation,
last-seat competition, concurrent payments, refund reconciliation, campus
scope, student ownership, applicant uploads, import preview and replay,
and workbook export. The guide also requires additional tests for published
grades, policies, prerequisites, graduation, and other production workflows.
