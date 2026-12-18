# CLAUDE.md

WeFix - maintenance requests for residential buildings: a .NET 11 API on EF Core and PostgreSQL with an Angular client
served by the same host. What it does, how to run it and every setting: `README.md`. Everything is in English: UI
texts, docs, comments, error titles.

## Commands

```bash
dotnet build K.Fixer.slnx
dotnet test --solution K.Fixer.slnx       # needs Docker; about 15 s
dotnet test --project tests/K.Fixer.Api.Tests -- --filter-class "*RequestFiltersTests"
dotnet csharpier format .                 # pre-commit checks the formatting
scripts/inspect-code.sh                   # JetBrains inspection, 0 findings (pre-push)
scripts/web-check.sh                      # Prettier, production build, Vitest (pre-push)
scripts/add-migration.sh <Name>           # EF Core migration and its Liquibase changeset
cd web && npm run api:gen                 # after a change of the HTTP contract; commit the document and the client
```

## Architecture

- **Projects**: `K.Fixer.Domain` (aggregates and rules; no EF Core, no ASP.NET Core, the time is a parameter) ←
  `K.Fixer.Persistence` (`AppDbContext`, mapping, migrations, seeding) ← `K.Fixer.Api` (host) and `K.Fixer.Seed`
  (one-off: reference and showcase data).
- **Vertical slices**: one operation = `Features/<Area>/<VerbNoun>.cs` with its request, response, `Map`, endpoint and,
  when there is more than one step, `Handler : IHandler`. Add its `Map` to `<Area>Endpoints`; `Program.cs` does not
  change. Routes are constants in `ApiEndpoints`, tags in `ApiTags`. A slice never calls another slice's handler.
- **Program.cs** has the blocks `builder { }` and `app { }`, one line per area; the code is in `Startup/`. Extension
  methods are C# extension blocks (`extension(WebApplicationBuilder builder) { ... }`), never `this` parameters.
- **Queries** are one chain from `db.<Set>` (or a scope such as `db.OfCompany(id)`) to the `Async` call:
  `WhereIf(given, predicate)` for an optional filter, a named filter (`WhoCanSignIn()`) when the condition has a meaning
  or repeats, then the order, and the projection to the response last. No repository. `AsNoTracking()` only when whole
  entities are read and not changed.
- **Writes** load the aggregate, call its method and save once. Rules live in the domain and throw `DomainException`
  (409 with a stable `code`); `xmin` turns a race into 409.
- **Access**: a role policy per endpoint group; what a role may see is in `MaintenanceRequestScopes` - anything else is
  404. `GetActorAsync` refuses a user disabled after the token was issued.
- **Schema**: Liquibase (`db/`) applies it, never the API. An applied changeset is never edited; add a migration.
- **Enums are stored by name**: sorting by such a column is alphabetical, so rank it explicitly (`RequestSort.Priority`).

## Conventions

- C# navigation: the MCP server `cwm-roslyn-navigator` (`.mcp.json`) - find symbols, references and callers with it
  instead of reading whole files.
- Warnings are errors; package versions only in `Directory.Packages.props`.
- Time comes from `TimeProvider`; tests use `FakeTimeProvider`.
- Every operation has HTTP tests on a real PostgreSQL: success, each refusal, the wrong role, someone else's record.
- `web/src/app/api` is generated - never edit it. How the client is written: `README.md`, "Web client".
