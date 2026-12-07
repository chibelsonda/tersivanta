# Architecture

Tersivanta uses a modular monolith. React owns presentation, local form state and route composition; TanStack Query owns server-state caching; ASP.NET Core owns authorization, validation, business rules and transactions; EF Core owns persistence; PostgreSQL owns relational integrity and concurrency primitives.

Feature modules have their own controllers, services, entities, requests and response DTOs. Shared API response wrappers, database context, public identifiers, audit fields and error handling live in `Common`/`Data` only when genuinely cross-cutting. Controllers never serialize entities directly.

The frontend follows the inspected tersivanta-react visual reference: deep indigo/cool slate tokens, responsive sidebar/topbar shell, compact workspaces, and right-aligned workspace actions. Authentication remains behind an explicit API boundary while the database model is prepared for institution/campus scoped JWT claims. Production auth follows Class Pilot's JWT bearer + refresh-session pattern and must be enabled before deployment.
