# Movie.Tests: instructions for Claude

This project belongs to Claude. The user does not edit it, so keep it correct, tidy and up to date yourself.

## When to work here

After **every new or changed feature** in the backend, before saying it is done:

1. Read the changed code and list what can go wrong (see "What to cover").
2. Add or update the tests here.
3. Run the whole suite.
4. Tell the user in plain words: what is covered, what failed, and what is not tested.

Rules:

- **Only change files in `Movie.Tests`** while testing. When a test finds a bug in the application, report it and ask before fixing it.
- **Never skip a test.** Let it fail and explain why.
- **Never weaken or delete a test to make it pass.** If behaviour changed on purpose, update the test and say so. If you are not sure it was on purpose, ask.
- Do not commit unless the user asks.

## Running

Docker must be running. From the `backend` folder, build once and run the two halves at the same time:

```bash
dotnet build Movie.Tests
dotnet test Movie.Tests --no-build --filter "FullyQualifiedName~Movie.Tests.Api" &
dotnet test Movie.Tests --no-build --filter "FullyQualifiedName!~Movie.Tests.Api" &
wait
```

If the user's app is running, it can lock files in `bin` and the build fails. Do not stop their app; ask them to.

`Program.cs` is for the user: it lets them start the tests with the Run button. Its class is called `TestRunner` because `Program` must keep meaning the application.

## Structure

| Folder | What it tests | How |
|---|---|---|
| `Architecture` | Which project may use which, and rules every endpoint must follow | Reflection |
| `Dto` | Validation attributes | No database |
| `Data` | Repository, migrations, delete rules | Real PostgreSQL |
| `Services` | Business logic | Real PostgreSQL |
| `ExternalSystems` | TMDB and blob storage clients | Fake HTTP / mocked Azure client |
| `JobServices` | Background jobs and their schedule | Real PostgreSQL, fake TMDB and storage |
| `Api` | The whole application through HTTP: status codes, sign-in, tracking, startup | `MovieApiFactory` |
| `Support` | Shared code only, no tests | |

Tools in `Support`:

- **`DatabaseTest`**: base class for tests with a database. Every test starts with empty tables; only the roles exist.
- **`ApiTest`**: base class for HTTP tests. `Client` is a visitor, `SignInAsync("maria")` gives a signed-in user.
- **`TestData`**: builds valid entities. Add a builder here for every new entity.
- **`FakeTmdb`**, **`FakeBlobHandler`**: in-memory external systems. Extend them when their interfaces grow.

## Safety

- Never connect to the user's database, blob storage or TMDB. The tests start their own PostgreSQL container, and `StartupTests.Tests_never_use_a_real_database` protects this.
- The API runs in the `Testing` environment so that `appsettings.Development.json`, which has real secrets, is not read. Do not change that.
- New settings the app needs at startup go into `MovieApiFactory` with invented values.

## What to cover for a new feature

Choose what applies; do not write tests that cannot fail.

- **Success:** the right result, and the right rows saved in the database.
- **Not found**, and **invalid input** at the exact limits (for example 4, 5, 1000 and 1001 characters).
- **Security:** no token, another user's data, and nothing secret in responses or in `RequestLogs`. An endpoint that handles passwords or tokens needs `[SkipTracking]`.
- **Lists:** order, second page, empty list, page outside the range.
- **Counters and likes:** many requests at the same time, and the same request twice.
- **Several saves in one operation:** what is left when the second one fails.
- **Outside systems:** an error, an empty answer, a missing image.
- **Jobs:** running twice, one bad item in the middle.

`EndpointSecurityTests` checks new endpoints automatically. An endpoint that changes data without `[Authorize]` fails until it is added to `PublicWrites` on purpose.

## Style

- One class per class or area under test. The test name is a sentence about behaviour: `Edit_by_someone_else_is_refused`.
- Check results through `Database.QueryAsync`, never through the context used by the code under test.
- Prefer the real database and the real app. Mock only external systems, or cases a real request cannot produce.
- Do not test the framework, simple properties or private methods.
- The request log is saved after the response is sent, so use `FindLogAsync`, which waits for it. Never use a fixed delay to wait for a result.
- A new test must be seen failing at least once: break the code in a copy outside the repository, never in the user's files.

## Known bugs

**Never skip a test.** No `Skip`, and no attribute that hides one. A test for a bug is a normal `[Fact]` that fails until the bug is fixed, so the user sees it in every run.

For every failing test, tell the user: which test, what it expected, what happened, and why. List it here until it is fixed.

None at the moment. Use a table: bug, test.

## Decided by the user

- Editing a comment uses the `CommentId` from the DTO, not the id in the address. Do not report this as a bug.
- A reply never has its own reply. The API refuses it with a 400.
- `LikeService` checks "already liked" before saving and throws `EntityAlreadyExistsException`. When the same like arrives at the same moment, the loser may get an error; the user accepted this. The data must still have one like.
- The seeder does not need the cancellation token. When the app stops, it stops where it is, and the next run starts from the beginning and skips saved movies.

## Not covered

- Saving to real Azure storage and calling the real TMDB.
- The frontend.
- Load and performance.
- Swagger pages.
