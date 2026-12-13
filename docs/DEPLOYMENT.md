# Deployment

Configure these values outside source control. The API fails fast when the database connection, production JWT key or production CORS origins are missing:

- `TERSIVANTA_CONNECTION_STRING` — PostgreSQL connection string.
- `TERSIVANTA_JWT_SIGNING_KEY` — a high-entropy production signing key.
- `TERSIVANTA_ALLOWED_ORIGINS` — comma-separated HTTPS frontend origins.
- `TERSIVANTA_EMAIL_WEBHOOK_URL` — HTTPS endpoint for password-reset and verification messages.
- `TERSIVANTA_EMAIL_API_KEY` — secret bearer credential for the email endpoint.
- `TERSIVANTA_WEB_APP_URL` — HTTPS origin used to build action links.
- `TERSIVANTA_PAYMENT_WEBHOOK_KEY` is the secret for the provider-neutral settlement integration.

Apply migrations with `dotnet ef database update --project backend/Tersivanta.Api.csproj` or generate and review a SQL script with `dotnet ef migrations script --project backend/Tersivanta.Api.csproj`. Do not run the development seeder or use default credentials in production. Build the React app with `npm run build`, serve it behind HTTPS, proxy `/api` to the API, and verify `/health`. Production deployment is intentionally not executed from this workspace.

## PayMongo hosted checkout

Configure the following keys through the API's secret and environment
configuration. Replace `<institution-uuid>` with the institution's public UUID.

| Environment variable | Value |
| --- | --- |
| `PayMongo__Institutions__<institution-uuid>__SecretKey` | PayMongo test key in Development or Testing, or an approved live key in production |
| `PayMongo__Institutions__<institution-uuid>__WebhookSecret` | Signing secret of this institution's PayMongo webhook |
| `PayMongo__Institutions__<institution-uuid>__PaymentMethodTypes` | Comma-separated enabled PayMongo methods. The default is `qrph` |
| `PayMongo__Institutions__<institution-uuid>__EnableLivePayments` | Set to `true` after institution approval and sandbox verification. Applies outside Development and Testing |
| `TERSIVANTA_WEB_APP_URL` | Public HTTPS origin of the React app |

Register `checkout_session.payment.paid` at
`/api/v1/finance/payment-webhooks/paymongo/<institution-uuid>` on the public
HTTPS API. Use a separate test database and test-mode PayMongo keys for the
sandbox. Verify successful payment, duplicate delivery, expiry, and return to
the portal before enabling live payments. A successful redirect only returns
the browser to the app. [PayMongo sandbox walkthrough](https://docs.paymongo.com/docs/payment-channels-hosted-checkout-quick-start) and [go-live checklist](https://docs.paymongo.com/docs/payment-channels-go-live-checklist).

Keep the same merchant account while there are open checkouts. If a session
failed to return to the app after creation, accounting can use the provider's
session ID to recover it. Retrying an unconfirmed creation uses its original
idempotency key within 23 hours. Outside that window, or after rotating the API
key, use recovery so a retry does not create a second payable session.
