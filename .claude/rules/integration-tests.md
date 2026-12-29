---
paths:
  - "tests/**/*.cs"
  - "tests/**/*.verified.txt"
---

# Integration tests

Examples to follow: `Features/Images/EditImageTests.cs`, `Features/Articles/GetArticleListTests.cs`.

## Scope

- Every endpoint needs one success test. Tests for failures are optional: add them when asked or when fixing a bug.
- Test through HTTP with `Client`. Do not call handlers or validators directly.

## Structure

- `Features/<Area>/<UseCase>Tests.cs`, inheriting from `TestBase`, with the factory passed through the constructor.
- Name tests `Should_<Result>_When_<Condition>`, and separate `// Arrange`, `// Act` and `// Assert`.
- Tests of login or real authorization inherit from `AccountTestBase` and use `AccountClient`; `Client` is always an admin.

## Arrange

- Set only the values the test depends on; `BlogDataGenerator` fills the rest. Set every value that ends up in a snapshot.
- Set `AuthorId = UserId` on articles and comments.
- The seeder saves and detaches each entity, so reads through `Context` return fresh data.

## Act

- Send the DTO from `Contracts` with `PostAsJsonAsync` or `PutAsJsonAsync`. Use `entity.Id.Value` in URLs.

## Assert

- Check the status code first, then the effect: the database through `Context` for commands, the body for queries.
- For deletes, use `IgnoreQueryFilters()` and check that `Meta_IsActive` is false.
- Use `Verify(entity)` or `VerifyJson(body)` for whole objects, and `Assert.Multiple` for a few properties.
- A new snapshot test fails on its first run and writes a `.received.txt` file. Check its content, rename it to `.verified.txt` and run the test again. Never accept a snapshot unread.
- Delete files that the test writes to disk in a `finally` block.
