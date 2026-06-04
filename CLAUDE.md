# CopilotDemo

A .NET 10 app that lists Active Directory / LDAP users in a co-hosted Blazor WebAssembly UI styled with Tailwind CSS v4. Runs zero-config on seeded in-memory data. See README.md for the public overview and DEMO.md for the AI-demo runbook.

## Approach

- One ASP.NET Core 10 Web API (`CopilotDemo.API`) co-hosts the Blazor WASM client (`CopilotDemo.Web`) on a single origin: API under `/api`, WASM static files plus a fallback to `index.html` for client routes.
- Directory data comes from an `IDirectoryService` abstraction with two providers, selected by config: deterministic in-memory seed data (the default, no AD needed) and live LDAP via `Novell.Directory.Ldap.NETStandard`.
- `CopilotDemo.Shared.Contracts` is dependency-free records and is the only shared project the WASM client references. The client never references `CopilotDemo.Shared.Directory` (it pulls the server-only LDAP library).
- Services throw; `ExceptionMiddleware` maps exceptions to ProblemDetails. Controllers stay free of try/catch.
- Every UI screen has three states: loading, error, content.
- Scope is intentionally small: user list, live search and department filter, detail drawer with attributes and group memberships. No EF, no database, no SignalR, no auth, no Quartz in v1.

## Stack at a glance

| Layer | Tech |
|-------|------|
| API | ASP.NET Core 10 (`Microsoft.NET.Sdk.Web`), `CopilotDemo.API` |
| Web | Blazor WebAssembly 10 (`Microsoft.NET.Sdk.BlazorWebAssembly`), `CopilotDemo.Web` |
| Styling | Tailwind CSS v4 (CSS-first, `@tailwindcss/cli`, built via MSBuild target) |
| Directory | `Novell.Directory.Ldap.NETStandard` (live) plus seeded in-memory (default) |
| API docs | OpenAPI (`Microsoft.AspNetCore.OpenApi`) plus Scalar at `/docs` |
| Logging | Serilog (console plus rolling file under `logs/`) |
| Tests | xUnit, Moq, `Microsoft.AspNetCore.Mvc.Testing` (WebApplicationFactory), coverlet |

## Run

```bash
# build / test the whole solution
dotnet build CopilotDemo.slnx -c Release
dotnet test  CopilotDemo.slnx

# run (serves API + WASM on one origin)
dotnet run --project Applications/CopilotDemo.API
# dev URLs: http://localhost:5179 and https://localhost:7179
# API docs (Scalar): /docs    health: /health

# tailwind (from Applications/CopilotDemo.Web)
npm install
npm run css:build     # one-shot, minified
npm run css:watch     # during UI dev
```

`TreatWarningsAsErrors` is on, so "it builds" means zero errors and zero warnings.

## Hard rules

- File-scoped namespaces. Namespace equals folder path.
- Primary constructors on services and controllers. Never on records or entities.
- `sealed` on services. Never `sealed` on controllers.
- No `Async` suffix on method names. No `Dto` suffix on types. Methods are `SearchUsers`, `GetUser`, `GetDepartments`.
- No try/catch in controllers. Throw from services; `ExceptionMiddleware` maps to HTTP (`DirectoryException` to 502, `KeyNotFoundException` to 404, `ArgumentException` / `InvalidOperationException` to 400, otherwise 500).
- HTTP and contract models are `record`, not `class`.
- `CancellationToken ct` is the last parameter on async methods.
- `GlobalUsings.cs` per project for common usings.
- Three UI states everywhere: loading, error, content.
- Docs are concise. No emojis, no em-dashes. Do not guess APIs, flags, or package names; verify by reading code.

## Structure

```
CopilotDemo/
├── Applications/
│   ├── CopilotDemo.API/              # ASP.NET Core 10 Web API, co-hosts the WASM client
│   │   ├── Controllers/              # UsersController
│   │   ├── Extensions/               # ServiceExtensions, MiddlewareExtensions, ExceptionMiddleware
│   │   ├── GlobalUsings.cs, Program.cs
│   │   └── appsettings.json, appsettings.Development.json
│   └── CopilotDemo.Web/              # Blazor WebAssembly client
│       ├── Layout/                   # MainLayout, NavMenu
│       ├── Pages/                    # Home, Users
│       ├── Components/               # UserTable, UserDetailDrawer, SearchBar, Pagination, state cards
│       ├── Services/                 # DirectoryApiClient (typed HttpClient), ThemeService, Avatar, UserSort
│       ├── Styles/app.css            # Tailwind v4 input
│       ├── wwwroot/                  # index.html, css/ (built), js/, favicon.svg
│       └── package.json              # Tailwind css:build / css:watch
├── Shared/
│   ├── CopilotDemo.Shared.Contracts/ # records shared API <-> Web, zero deps
│   │                                 # DirectoryUser, DirectoryGroup, UserQuery, PagedResult<T>
│   └── CopilotDemo.Shared.Directory/ # IDirectoryService + providers + options + DI, server only
├── Tests/
│   ├── CopilotDemo.Shared.Directory.Tests/   # unit: in-memory provider search/filter/paging/get
│   └── CopilotDemo.API.Tests/                # integration: endpoints + co-host fallback to index.html
├── Directory.Build.props, Directory.Packages.props, nuget.config
├── CopilotDemo.slnx                  # six projects: 2 app, 2 shared, 2 test
└── .editorconfig
```

## Directory providers

The provider is chosen by the `Directory:Provider` key, bound to `DirectoryOptions` and wired in `CopilotDemo.Shared.Directory/ServiceCollectionExtensions.cs`. `InMemory` (default) registers `InMemoryDirectoryService` as a singleton; `Ldap` registers `LdapDirectoryService` as scoped.

In-memory (default, zero-config):

```json
{
  "Directory": { "Provider": "InMemory" }
}
```

Live LDAP / Active Directory, set in `appsettings.json` (or user-secrets / environment for the password):

```json
{
  "Directory": {
    "Provider": "Ldap",
    "Ldap": {
      "Host": "dc01.contoso.com",
      "Port": 389,
      "UseSsl": false,
      "BaseDn": "DC=contoso,DC=com",
      "BindDn": "CN=svc-directory,OU=Service Accounts,DC=contoso,DC=com",
      "BindPassword": "...",
      "UserFilter": "(&(objectCategory=person)(objectClass=user))"
    }
  }
}
```

`LdapDirectoryService` maps AD attributes (sAMAccountName, displayName, mail, title, department, telephoneNumber, physicalDeliveryOfficeName, userAccountControl for Enabled, memberOf for groups) to `DirectoryUser`, and wraps connection failures in `DirectoryException` so the API answers 502 rather than 500.
