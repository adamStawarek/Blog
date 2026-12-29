# CLAUDE.md

This file provides guidance to Claude Code (claude.ai/code) when working with code in this repository.

## Commands

Backend (.NET 11, from the repo root):

```bash
dotnet build --configuration Release
dotnet test --configuration Release   # needs Docker or Podman running (Testcontainers)
dotnet test tests/Blog.Clients.Web.Api.Tests.Integration --configuration Release --filter "FullyQualifiedName~CreateArticleTests"
dotnet format --verify-no-changes     # enforced by CI
dotnet build src/Blog.Clients.Web.Api --configuration NSwag   # regenerate the Angular API client
```

Frontend (Angular 19, from `src/Blog.Clients.Web.UI`): `npm install`, `npm start`, `npm run lint`, `npm run build`. There are no frontend specs.

Running locally:

```bash
# from infrastructure/: SQL Server (127.0.0.1,1533) and Seq (http://localhost:5555)
podman compose --env-file dev.env up -d

# from src/Blog.Clients.Web.Api: API, also launches the Angular dev server
dotnet run --launch-profile https

# from src/Blog.Clients.Cli (reads appsettings.json from the current directory)
dotnet run -- database apply-migrations   # also creates the Admin role
dotnet run -- users add --name X --email X --password X
dotnet run -- users assign-role --user X --role Admin

# from src/Blog.Infrastructure.DatabaseMigrations
dotnet ef migrations add NAME --startup-project ../Blog.Clients.Web.Api/Blog.Clients.Web.Api.csproj
```

The API's `appsettings.Development.json` points to a SQL Server installed on the machine (`Data Source=.`), not to the container.

Warnings are errors. Package versions belong in `Directory.Packages.props`, not in `.csproj` files.

## Architecture

`Blog.Domain` (entities, events), `Blog.Application` (abstractions, event handlers) and `Blog.Infrastructure` (EF Core, Hangfire, email, Google Drive) are shared by three hosts:

- **Web.Api** serves the API, the built Angular app and images under `/media`. It only enqueues jobs.
- **Jobs** runs the Hangfire server and contains the job implementations.
- **Cli** applies migrations, manages users and imports images.

### API features

- Each use case is one file in `Features/<Area>/`: a static class with a nested MediatR request, `Validator` and `Handler`, followed by a Carter endpoint. DTOs are in `Contracts/`. Handlers use `BlogDbContext` directly.
- To show the user a reason for a failure, throw `DomainException` (400). Validators produce 422. A failed `Result` becomes an empty 400 and its message is lost.
- Endpoints, not handlers, enqueue jobs and publish domain events, after the command succeeds.
- Login and password reset come from `MapIdentityApi<User>` under `/account`, not from `Features/Account`.

### Persistence

- `EntityBase<T>` provides typed ids (`Article.EntityId`), audit fields and soft delete. `Remove` becomes a soft delete, and a query filter hides inactive rows (`IgnoreQueryFilters()` shows them).
- New entity configurations inherit from `EntityBaseConfiguration<T>`. Table names are set in `BlogDbContext.OnModelCreating`.
- Every host must register an `AuditContext`, or saving fails. `ExecuteUpdate`/`ExecuteDelete` bypass audit and soft delete.

### Background jobs

The interface goes in `Blog.Application/Jobs` and the implementation in `Blog.Clients.Jobs/Jobs` (registered by scanning). A recurring job also needs `RegisterJob<T>()` in `JobsHostedService` and a `Hangfire:Jobs` appsettings entry whose `JobId` is the interface name; without the entry, startup fails.

### Images

Files are on disk, metadata is in the database. They are cached as immutable, so never overwrite a file under the same name. See `docs/adr` for this and other decisions.

### Frontend

- `core/api.generated.ts` is generated; do not edit it. Regenerate it after changing endpoints or contracts. The solution's Debug build does this too, Release does not.
- `core` is imported only by the app module, `shared` must not depend on other modules, and features are lazily loaded NgModules.
- New backend path prefixes must be added to `src/proxy.conf.js`.

### Integration tests

- Tests inherit from `TestBase` and share one database, which is cleared after each test. Every request runs as a mock admin; jobs and email are mocked.
- The schema comes from `EnsureCreated`, so tests do not detect missing or broken migrations.
- Arrange data with `BlogDbSeeder`. New entity types must be added to `BlogDataGenerator`.
- Snapshots use Verify; when output changes on purpose, update the `.verified.txt` file.
