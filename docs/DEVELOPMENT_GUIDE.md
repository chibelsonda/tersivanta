# Development guide

Run `npm install`, `npm run dev` for the frontend and `dotnet run --project backend/Tersivanta.Api.csproj` for the API. Copy `backend/appsettings.Development.json.example` to a local configuration and provide PostgreSQL. `npm run typecheck` validates the React TypeScript source, `npm run build` creates the production bundle, and `dotnet build backend/Tersivanta.Api.csproj` compiles the API.
