# Deployment

Configure PostgreSQL, `TERSIVANTA_CONNECTION_STRING` and a production JWT signing key outside source control. Run EF migrations, seed only explicitly selected demonstration data, build the React app, serve it behind HTTPS and proxy `/api` to the API. Production deployment is intentionally not executed from this workspace.
