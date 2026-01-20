# Repository Guidelines

## Project Structure & Module Organization
- `Mvc.Booker/` is the main ASP.NET Core MVC app (`Program.cs`, `Controllers/`, `Views/`, `Models/`, `Data/`).
- `Mvc.Booker/Areas/Identity/` contains Identity UI pages.
- `Mvc.Booker/wwwroot/` holds static assets (CSS/JS, Bootstrap, jQuery).
- `Mvc.Proj.AppHost/` is the Aspire AppHost for orchestrating local services.
- `Mvc.Proj.ServiceDefaults/` contains shared Aspire service defaults and telemetry setup.
- Solution entrypoint: `Mvc.Proj.slnx`.

## Build, Test, and Development Commands
- `dotnet build Mvc.Proj.slnx` builds the full solution.
- `dotnet run --project Mvc.Booker` runs the MVC app directly.
- `dotnet run --project Mvc.Proj.AppHost` runs the Aspire AppHost.
- `dotnet test` runs tests when test projects are added (none currently).

## Coding Style & Naming Conventions
- C# standard conventions: PascalCase for types/methods, camelCase for locals/parameters.
- 4-space indentation; keep Razor views tidy and aligned with HTML structure.
- Nullable reference types are enabled (`<Nullable>enable</Nullable>`); avoid suppressing warnings unless justified.
- Keep configuration in `appsettings.json` and `appsettings.Development.json`; prefer user secrets for local secrets.

## Testing Guidelines
- No test projects are present yet. If adding tests, follow `*.Tests` naming (e.g., `Mvc.Booker.Tests`).
- Use `dotnet test` at the repo root or target a specific test project.
- Name test classes after the subject (e.g., `HomeControllerTests`).

## Commit & Pull Request Guidelines
- This directory does not include a `.git` history, so no commit conventions are available.
- Suggested approach: concise, imperative commit messages (e.g., "Add booking view validation").
- PRs should describe the change, include repro/verification steps, and note any DB or config updates.

## Security & Configuration Tips
- `app.db` is a local SQLite database; do not commit production data.
- If updating EF migrations, add them under `Mvc.Booker/Data/Migrations/` and verify locally.
