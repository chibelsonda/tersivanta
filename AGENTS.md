# Tersivanta agent guide

## Frontend

- Use React with TypeScript and Vite. Do not reintroduce Vue, Pinia, Vue Router or Vue Query.
- Keep routes in `src/App.tsx`, shared application chrome in `src/app/layouts`, reusable UI helpers in `src/shared`, and API contracts in `src/services/api.ts`.
- Use the configured `@/` alias for every local frontend import; do not add new `../` or `./` application imports.
- Prefer Tailwind utility classes for new and modified UI layout, spacing, typography, color, borders and responsive behavior. Reuse custom CSS only for shared primitives that are not practical to express with the existing Tailwind setup.
- Use the shared `@/shared/components/FormControls` wrappers for buttons, inputs, selects and textareas; those wrappers are backed by Headless UI primitives. Use Headless UI `Dialog`, `Listbox`, `Combobox`, `Menu`, `Popover`, `Switch` and related components for interactive overlays and selection patterns instead of introducing raw controls.
- Use TanStack Query for server state, Zustand only for cross-page UI state, React Hook Form/Zod for non-trivial forms, and TanStack Table for data-heavy tables.
- Preserve the deep-indigo/cool-slate visual system, responsive layout, light/dark mode and compact workspace patterns from the inspected `tersivanta-react` reference.
- Do not use mock records or browser persistence in place of the ASP.NET API.

## Backend

- Keep feature folders under `backend/Features` and use typed request/response DTOs.
- Controllers must derive from `BaseApiController`; use the shared `ApiResponse<T>` envelope and FluentValidation.
- Scope all queries and commands to the institution claim, use public UUIDs at API boundaries, and keep business rules in services.
- Add EF migrations for schema changes and use the existing seeder only for fictional development data.

## Verification

Run `npm run typecheck`, `npm run build`, `npm run format:check`, `dotnet build backend/Tersivanta.Api.csproj --no-restore`, and `dotnet format whitespace backend/Tersivanta.Api.csproj --no-restore` for substantial changes.
