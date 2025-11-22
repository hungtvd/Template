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
