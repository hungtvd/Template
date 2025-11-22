# Template

This repository is a .NET 8.0 microservice template structured as several projects:

- `Template.API` — Web API host (controllers, Swagger, authentication, DI composition).
- `Template.Infrastructure` — EF Core DbContext, repositories, and infrastructure services (email, current user, seeding).
- `Template.Core` — Domain models, enums, interfaces, exceptions and shared domain logic.
- `Template.Shared` — Shared middleware and small helpers (exception middleware, validation filter).
- `Template.Modules.*` — Feature modules (Auth, Users, Sample, etc.) with their own DTOs and services.
- `Template.Scheduler` — background worker host (Hangfire) that can run jobs using `Template.Infrastructure`.

Principles and architecture
- Projects are separated by responsibility: `Core` for domain, `Infrastructure` for persistence & integrations, `API` for HTTP surface and composition.
- Modules are small, focused and register themselves into the host via `ServiceCollection` extension methods.
- Authentication uses ASP.NET Core Identity with JWT access tokens and refresh tokens (refresh tokens are persisted via `UserManager` authentication tokens).
- EF Core Migrations live in `Template.Infrastructure/Migrations` and the API startup applies pending migrations at launch.

**Infrastructure**
- **Overview:** The solution follows an Onion/Clean-style layering with the domain at the center and outer implementation layers:
  - **`Template.Core`**: domain models, interfaces, enums, and exceptions (no project references).
  - **`Template.Infrastructure`**: EF Core `ApplicationDbContext`, repositories, Identity integration and concrete implementations (references `Template.Core`).
  - **`Template.API`**: the HTTP host and composition root (references `Core` and `Infrastructure`).
  - **Modules (`Template.Modules.*`)**: feature modules (Auth, Users, Sample) that reference `Core` and are wired into `API`.
- **PlantUML diagram:** A visual diagram of the current infrastructure is included at `docs/infrastructure.puml`. To render it locally:

```powershell
# Install PlantUML (or use VSCode PlantUML extension)
# java -jar plantuml.jar docs/infrastructure.puml
```

- **Current note / anomaly:** `Template.Infrastructure` currently contains `ProjectReference` entries to some module projects (for example `Template.Modules.Users` and `Template.Modules.Auth`). Those references are unusual for a strict Onion/Clean layering because they make an outer module a dependency of the infrastructure layer. This likely exists for convenience (seeding or test helpers) but can introduce coupling and circular dependency risk.

- **Recommendations:**
  - **Keep dependencies pointing inward.** Prefer `Infrastructure` -> `Core` and `API` -> `Infrastructure` / `Modules` (not the other way around).
  - **Move shared abstractions into `Core` or a carefully-designed `Shared` project** so `Infrastructure` can implement them without referencing feature modules.
  - **Isolate seed data / test helpers.** If `Infrastructure` needs module types for seeding, consider exposing seed data via module extension methods that `API` calls at startup, or create a small `Bootstrap` project used only at runtime.
  - **Add a CI check or script** that fails the build if a project references a higher-layer project (I can add a script for this if desired).

Getting started

Prerequisites
- .NET SDK 8.x installed
- SQL Server / LocalDB (or change connection string in `Template.API/appsettings.json`)

Clone the repo

```powershell
git clone <repo-url> MyApp
cd MyApp
```

Build and run

```powershell
dotnet build
cd Template.API
dotnet run
```

The API will run and by default serve Swagger UI at `/swagger`.

Database and migrations
- An initial migration `InitialCreate` is included under `Template.Infrastructure/Migrations`.
- The API will apply pending migrations at startup (controlled by code in `Program.cs`).
- To manually create migrations:

  - Install EF tool (once):
    ```powershell
    dotnet tool install --global dotnet-ef --version 8.*
    ```
  - Create migration:
    ```powershell
    dotnet ef migrations add MyMigration --project "Template.Infrastructure" --startup-project "Template.API" --output-dir Migrations
    ```
  - Apply migrations:
    ```powershell
    dotnet ef database update --project "Template.Infrastructure" --startup-project "Template.API"
    ```

Seeding
- The app seeds roles and a default admin from `appsettings.json` (`DefaultAdmin` section) at startup using `IdentitySeeder`.

Authentication (JWT + Refresh token)
- Login endpoint: `POST /api/auth/login` accepts `LoginDto` and returns `TokenResult` with `Token`, `ExpiresAt`, `RefreshToken`, `RefreshExpiresAt`.
- Refresh endpoint: `POST /api/auth/refresh` accepts `RefreshRequest { UserName, RefreshToken }` and returns a new `TokenResult` (rotates refresh token).
- Logout endpoint: `POST /api/auth/logout` removes stored refresh token for the current user.

Change namespace / use as template

This repo is designed to be used as a starter template. To rename the root namespace (and project/folder names) use the `Change-Namespace.ps1` script.

Example preview (won't write changes):

```powershell
# From repo root — preview replacements only
powershell -ExecutionPolicy Bypass -File ./Change-Namespace.ps1 -Old "Template" -New "MyCompany" -Path . -WhatIf
```

Example apply (perform changes):

```powershell
# BE CAREFUL: this will change files and rename folders. Make a commit or backup first.
powershell -ExecutionPolicy Bypass -File ./Change-Namespace.ps1 -Old "Template" -New "MyCompany" -Path . -Apply
```

Notes about `Change-Namespace.ps1`:
- The script ignores `bin/`, `obj/`, `.git/`, and `.vs/` folders by default.
- It performs textual replacements with word boundaries to avoid partial matches.
- It will rename folders that start with the old name (e.g. `Template.API` -> `MyCompany.API`) when `-Apply` is used.
- Always preview changes first (do not pass `-Apply`) and commit or backup before applying.

Using this template (quick-start)

You can use this repository as a dotnet template so that new projects are generated with a custom root name (for example `AVOD`) instead of `Template`.

- Install the template locally from the repo root:

```powershell
dotnet new -i .\
```

- Create a new solution based on this template and set the root name (replaces occurrences of `Template`):

```powershell
dotnet new template-solution -n AVOD
cd AVOD
dotnet restore
dotnet build
```

- Notes:
  - `sourceName` in `.template.config/template.json` is set to `Template`, so `dotnet new` will replace occurrences of that token with the name you provide (here `AVOD`).
  - This is a textual replacement; always build and run tests after generation and review the code.

If you cloned the repository directly and prefer to rename in-place, run the `Change-Namespace.ps1` script (preview with `-WhatIf` first, then `-Apply` when ready):

```powershell
# Preview only
powershell -ExecutionPolicy Bypass -File .\Change-Namespace.ps1 -Old "Template" -New "AVOD" -Path . -WhatIf

# Apply changes (after review)
powershell -ExecutionPolicy Bypass -File .\Change-Namespace.ps1 -Old "Template" -New "AVOD" -Path . -Apply
```

If you'd like, I can add an interactive `init.ps1` that prompts for a name and performs either the `dotnet new` flow or runs the namespace-change script after cloning.

Recommendations when adopting the template
- Replace `Jwt:Key` and `DefaultAdmin:Password` with secure secrets (use user secrets / environment variables in development and a secret store in production).
- Consider running EF migrations as a separate deployment step instead of automatically in the app for multi-instance deployments.
- Review the refresh-token storage strategy: currently tokens are stored via `UserManager` authentication tokens — change to a dedicated table if you need revocation history or device-based tokens.

Developer utilities included
- Global model validation filter — avoids repeated `ModelState.IsValid` checks in controllers.
- Global exception middleware — maps `DomainException` / `NotFoundException` to appropriate HTTP responses.
- Swagger (Swashbuckle) configured for API exploration.

If you want I can:
- Walk through renaming the namespace live and verify the solution builds under the new name.
- Move refresh-token persistence to a dedicated table and add blacklist/rotation history.
- Add generation of XML docs and include them in Swagger responses.

---

If you want me to proceed with any of the follow-ups above, tell me which and I will implement it next.
