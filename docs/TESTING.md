# Testing

Frontend verification uses strict TypeScript, ESLint, Prettier, Vitest and Playwright. Backend verification uses xUnit integration tests against PostgreSQL for unique constraints, transaction behavior, authorization scope and concurrency. Critical acceptance scenarios include admission conversion, duplicate/last-seat enrollment, prerequisite rejection, ledger reconciliation, grade release and cross-campus isolation.
