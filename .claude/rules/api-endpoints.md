---
paths:
  - "src/Blog.Clients.Web.Api/Features/**/*.cs"
  - "src/Blog.Clients.Web.Api/Contracts/**/*.cs"
---

# API endpoints

Examples to follow: `Features/Images/EditImage.cs` (command), `Features/Images/GetImageList.cs` (paged query).
`Features/Account` is an exception (Identity, no MediatR); do not copy it.

## Structure

- One file per use case, `Features/<Area>/<UseCase>.cs`: static class `<UseCase>` with `Command` or `Query`, `Response` (queries only), `Validator`, `Handler`; then class `<UseCase>Endpoint : ICarterModule` in the same file.
- Names: `CreateX`, `EditX`, `DeleteX`, `GetX`, `GetXList`.
- Add `using static ...Features.<Area>.<UseCase>;` so the endpoint can use the nested types.
- Handlers, validators and Carter modules are found by scanning. Do not register them.

## Endpoint

- Route is `api/<plural>`; nested resources are `api/articles/{articleId}/comments`. POST creates, PUT edits, DELETE deletes.
- Keep it thin: map the request, send it with `ISender`, return `Results.BadRequest()` if `result.IsFailed`, then enqueue jobs or publish events, then return `Results.Ok(...)`.
- Map with Mapster's `Adapt`. Set route ids on the command after mapping.
- Create returns the new id as a `Guid` (`result.Value.Value`). Edit and delete return an empty `Results.Ok()`.
- Admin endpoints need `.RequireAuthorization(BlogAuthPolicies.AdminAccess)`, signed-in users `.RequireAuthorization()`. Without either, the endpoint is public.
- Always add `.WithTags("<Area>")` and a unique `.WithName(...)`; add `.Produces<T>()` when there is a body. The Angular client is generated from these.

## Handler

- Commands return `Result` or `Result<X.EntityId>`, queries `Result<Response>`.
- For a missing entity, use `FirstOrDefaultAsync` and throw `DomainException("<Entity> not found.")`. Older handlers use `FirstAsync`, which gives a 500; do not copy that.
- For a broken business rule, throw `DomainException` with a message for the user. Do not use `Result.Fail`: its message never reaches the user.
- Queries use `AsNoTracking()` and project to `Response` in `Select`; do not load entities with `Include`.
- Paged queries: `Page` starts at 0; order by a unique key last (`.ThenBy(x => x.Id)`) so that paging is stable.
- Get the current user from `IApplicationUserProvider`. Public queries must hide unpublished articles from non-admins.
- Pass the `CancellationToken` to every async call.

## Validator

- Every command and query has one, and it must be `public`. Scanning skips internal validators without any error, so the rules would never run.
- It checks only the shape of the input. Checks that need the database belong in the handler.
- `MaximumLength` must equal `HasMaxLength` in the entity's configuration in `Blog.Infrastructure/Database/EntityConfigurations`.
- Use `IsInEnum()` for enums, `NotEmpty()` for ids, and `InclusiveBetween` to limit `ItemsPerPage`.
- Add `WithMessage` to `Must` rules; the default message does not say what is wrong.

## DTOs

- `Contracts/<UseCase>Request.cs` and `<UseCase>Response.cs`, one class per file. Never return an entity or the handler's `Response`.
- Mark properties `required` unless they are optional; optional ones are nullable.
- Ids are `Guid`, not `EntityId`. Route ids are not part of the request DTO.
- Lists inherit from `PageableRequest` and `PageableResponse<TItem>`, with the item as a nested `sealed record`. Bind them with `[AsParameters]`.
- Property names must match `Command`, `Query` and `Response`. Mapster silently leaves unmatched ones empty.

## When done

- Regenerate the Angular client.
- Add an integration test.
