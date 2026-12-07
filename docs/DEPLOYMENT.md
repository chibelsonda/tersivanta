# Deployment

Configure these values outside source control. The API fails fast when the database connection, production JWT key or production CORS origins are missing:

- `TERSIVANTA_CONNECTION_STRING` — PostgreSQL connection string.
- `TERSIVANTA_JWT_SIGNING_KEY` — a high-entropy production signing key.
- `TERSIVANTA_ALLOWED_ORIGINS` — comma-separated HTTPS frontend origins.
- `TERSIVANTA_EMAIL_WEBHOOK_URL` — HTTPS endpoint for password-reset and verification messages.
- `TERSIVANTA_EMAIL_API_KEY` — secret bearer credential for the email endpoint.
- `TERSIVANTA_WEB_APP_URL` — HTTPS origin used to build action links.
- `TERSIVANTA_PAYMENT_WEBHOOK_KEY` — secret used to authenticate payment settlement webhooks.

Apply migrations with `dotnet ef database update --project backend/Tersivanta.Api.csproj` or generate and review a SQL script with `dotnet ef migrations script --project backend/Tersivanta.Api.csproj`. Do not run the development seeder or use default credentials in production. Build the React app with `npm run build`, serve it behind HTTPS, proxy `/api` to the API, and verify `/health`. Production deployment is intentionally not executed from this workspace.
