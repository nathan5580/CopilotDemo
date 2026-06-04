You are working on CopilotDemo, a .NET 10 app that lists Active Directory / LDAP users in a Blazor WebAssembly UI co-hosted by an ASP.NET Core API. It runs zero-config on seeded in-memory data and styles the UI with Tailwind CSS v4.

Read CLAUDE.md at the repo root before making non-trivial changes.

## Overview

One ASP.NET Core 10 Web API (`CopilotDemo.API`) co-hosts the Blazor WebAssembly client (`CopilotDemo.Web`) on a single origin. The API serves controllers under `/api`, OpenAPI plus Scalar docs at `/docs`, the WASM static files, and a fallback to `index.html` so client routes survive a refresh.

Directory data comes from an `IDirectoryService` abstraction with two interchangeable providers, selected by the `Directory:Provider` config key: `InMemory` (deterministic seed data, the default, registered as a singleton) and `Ldap` (live `Novell.Directory.Ldap.NETStandard`, registered as scoped). No EF, no database, no SignalR, no auth in v1.

## Structure

- `Applications/CopilotDemo.API`: host application, `UsersController`, `Extensions/` (service registration, middleware pipeline, `ExceptionMiddleware`), Serilog, OpenAPI/Scalar.
- `Applications/CopilotDemo.Web`: Blazor WebAssembly client, `Pages/`, `Components/`, `Services/` (`DirectoryApiClient`, `ThemeService`), Tailwind input in `Styles/app.css`, `package.json` for the CSS build.
- `Shared/CopilotDemo.Shared.Contracts`: dependency-free records shared API to Web (`DirectoryUser`, `DirectoryGroup`, `UserQuery`, `PagedResult<T>`). This is the only shared project the WASM client references.
- `Shared/CopilotDemo.Shared.Directory`: `IDirectoryService`, `InMemoryDirectoryService`, `LdapDirectoryService`, `DirectoryOptions`, DI wiring. Server only; the WASM client must never reference it because it pulls the LDAP library.
- `Tests/CopilotDemo.Shared.Directory.Tests` and `Tests/CopilotDemo.API.Tests`: xUnit test projects.

The solution (`CopilotDemo.slnx`) contains exactly six projects: two applications, two shared, two test.

## Hard rules

- File-scoped namespaces; namespace equals folder path.
- Primary constructors on services and controllers. Never on records or entities.
- `sealed` on services. Never `sealed` on controllers.
- No `Async` suffix on method names. No `Dto` suffix on types. Method names stay clean: `SearchUsers`, `GetUser`, `GetDepartments`.
- No try/catch in controllers. Throw from services and let `ExceptionMiddleware` map exceptions: `DirectoryException` to 502, `KeyNotFoundException` to 404, `ArgumentException` / `InvalidOperationException` to 400, otherwise 500. The single exception is a missing user by id, which the controller returns directly as `NotFound()`.
- HTTP and contract models are `record`, not `class`.
- `CancellationToken ct` is the last parameter on every async method, threaded from the controller through the service to the provider.
- One `GlobalUsings.cs` per project for common usings.
- Every UI screen has three states: loading, error, content.
- Do not add EF, a database, SignalR, auth, or new architecture; follow the existing single-context shape.

## Build = zero warnings

`TreatWarningsAsErrors` is on in `Directory.Build.props`, so a successful build means zero errors and zero warnings. Package versions are managed centrally in `Directory.Packages.props`; add a version there, reference it without a version in the csproj.

## How to run

```bash
dotnet build CopilotDemo.slnx -c Release          # zero warnings
dotnet test  CopilotDemo.slnx                      # green
dotnet run --project Applications/CopilotDemo.API  # serves API + WASM on one origin
```

Dev URLs: http://localhost:5179 and https://localhost:7179. Scalar docs at `/docs`, health at `/health`. For UI styling, run `npm install` then `npm run css:watch` from `Applications/CopilotDemo.Web`; the build also runs `css:build` via an MSBuild target when `node_modules` exists.

## How to add an endpoint

1. Add or extend a `record` in `Shared/CopilotDemo.Shared.Contracts` for the request and response shape.
2. Add the method to `IDirectoryService`, then implement it in BOTH providers: `InMemoryDirectoryService` and `LdapDirectoryService`. The interface has two implementations; forgetting the LDAP one is the easy miss.
3. Add the action to `UsersController` (or a new controller): primary constructor for DI, `[HttpGet]`/route attribute, OpenAPI `[ProducesResponseType]` annotations, `CancellationToken ct` last, no try/catch. Throw from the service for error cases.
4. Add a method to `DirectoryApiClient` (typed `HttpClient`) so pages and components have a typed call. Components never touch `HttpClient` directly.
5. Consume it from a page or component.

## How to add a page

1. Create `Pages/<Name>.razor` with an `@page "/route"` directive and `@inject DirectoryApiClient Api`.
2. Add a nav link in `Layout/NavMenu.razor`.
3. Implement the three UI states, reusing the existing `TableSkeleton`, `EmptyState`, and `ErrorState` components and Tailwind v4 utility classes. Keep it accessible (keyboard focus, aria labels, Esc to close drawers).

## Testing expectations

- xUnit across both test projects; `dotnet test` must be green and warning-free.
- Unit tests cover the in-memory provider: case-insensitive search over name/email/username, department filter, paging math, get-by-id hit and miss, distinct sorted departments, and that options binding selects the right provider.
- Integration tests use `WebApplicationFactory<Program>` via `DirectoryApiFactory`, which pins `Directory:Provider` to `InMemory`. They cover the users list, search, paging, 200 and 404 by id, departments, the co-host fallback returning `index.html`, and `/health`.
- Add `coverlet.collector` for coverage on new test projects.
- When a change touches a feature, add or update both unit and integration tests in the same change.

## Working rules for AI changes

- Prefer small, reviewable changes scoped to the request; do not touch unrelated files.
- Keep `CopilotDemo.Shared.Contracts` dependency-free and never reference `CopilotDemo.Shared.Directory` from the WASM client.
- Verify APIs, flags, and package names against the code rather than guessing.
- Docs and comments: concise, no emojis, no em-dashes.
