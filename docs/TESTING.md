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

The current API suite covers the health endpoint, shared unauthorized
responses, validation envelopes, migration application and demo seeding.
Additional workflow coverage should be added as each transactional feature is
stabilized. Critical acceptance scenarios include admission conversion,
duplicate/last-seat enrollment, prerequisite rejection, ledger
reconciliation, grade release and cross-campus isolation.
