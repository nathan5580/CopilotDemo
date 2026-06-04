# CopilotDemo — Design Spec

**Date:** 2026-06-04
**Status:** Approved (ready to implement)
**Owner:** nathan5580

This document is the single source of truth for implementing CopilotDemo. Every implementation
agent must read it fully before writing code. Where it says "match n8Booking", read the referenced
file at `/Users/home/RiderProjects/n8Booking/...` and adapt the pattern (do not copy product-specific
content like Stripe, SignalR booking hubs, auth, i18n, multi-tenant).

---

## 1. Goal

A small but polished **.NET 10** application that lists **Active Directory / LDAP users** in a
**co-hosted Blazor WebAssembly** UI styled with **Tailwind CSS v4**. Its purpose is to be a clean,
conventions-correct playground for demonstrating how Claude / GitHub Copilot build features, write
docs, debug, and test. It must run **zero-config** for anyone who clones it.

## 2. Locked decisions

| Decision | Choice |
|----------|--------|
| AD data source | `IDirectoryService` abstraction with **two providers**: real LDAP via `Novell.Directory.Ldap.NETStandard`, and a seeded **in-memory** provider. Selected by config. In-memory is the default so the repo runs with no AD. |
| Feature scope (v1) | User **list + live search/filter + detail panel** (attributes + group memberships). |
| Auth | **None** in v1. (Auth is a future demo act.) |
| Demo deliverable | A polished **Markdown** timeline/presentation doc (`DEMO.md`). No GitHub issues. |
| License | MIT |
| GitHub | Public repo `nathan5580/CopilotDemo` |

## 3. Solution structure

Mirror n8Booking's *shape*, scaled down (YAGNI — no `Databases/`, no per-context explosion).

```
CopilotDemo/
├── Applications/
│   ├── CopilotDemo.API/              # ASP.NET Core 10 Web API — co-hosts the WASM client
│   │   ├── Controllers/              # UsersController
│   │   ├── Extensions/               # ServiceExtensions, MiddlewareExtensions, ExceptionMiddleware
│   │   ├── GlobalUsings.cs, Program.cs
│   │   └── appsettings.json, appsettings.Development.json
│   └── CopilotDemo.Web/              # Blazor WebAssembly client
│       ├── Layout/                   # MainLayout, NavMenu
│       ├── Pages/                    # Home, Users
│       ├── Components/               # UserTable, UserDetailDrawer, SearchBar, state components
│       ├── Services/                 # DirectoryApiClient (typed HttpClient), ThemeService
│       ├── Styles/app.css            # Tailwind v4 input
│       ├── wwwroot/                  # index.html, css/ (built), favicon.svg, appsettings (none)
│       ├── _Imports.razor, App.razor, GlobalUsings.cs, Program.cs
│       └── CopilotDemo.Web.csproj
├── Shared/
│   ├── CopilotDemo.Shared.Contracts/ # records shared API<->Web — ZERO deps
│   │   └── DirectoryUser, DirectoryGroup, UserQuery, PagedResult<T>
│   └── CopilotDemo.Shared.Directory/ # IDirectoryService + providers + options + DI ext — SERVER ONLY
│       └── references Contracts + Novell.Directory.Ldap.NETStandard
├── Tests/
│   ├── CopilotDemo.Shared.Directory.Tests/   # unit: in-memory provider search/filter/paging/get
│   └── CopilotDemo.API.Tests/                # integration: GET /api/users, search, fallback->index.html
├── Directory.Build.props
├── Directory.Packages.props
├── nuget.config
├── CopilotDemo.slnx
├── .editorconfig
├── .gitignore
├── LICENSE                           # MIT, author nathan5580, year 2026
├── CLAUDE.md
├── README.md
├── DEMO.md
├── docs/superpowers/specs/...        # this file
└── .github/
    ├── copilot-instructions.md
    ├── dependabot.yml
    ├── pull_request_template.md
    ├── ISSUE_TEMPLATE/ (bug_report.md, feature_request.md, config.yml)
    └── workflows/ci.yml
```

**Critical isolation:** `CopilotDemo.Shared.Contracts` is dependency-free (just records) and is the
ONLY shared project the WASM client references. The client must never reference
`CopilotDemo.Shared.Directory` (it pulls the LDAP library, which is server-only).

## 4. Build conventions (read n8Booking's files and adapt)

- **`Directory.Build.props`** — exactly:
  ```xml
  <Project>
    <PropertyGroup>
      <TargetFramework>net10.0</TargetFramework>
      <ImplicitUsings>enable</ImplicitUsings>
      <Nullable>enable</Nullable>
      <TreatWarningsAsErrors>true</TreatWarningsAsErrors>
      <NoWarn>$(NoWarn);CS9113</NoWarn>
    </PropertyGroup>
  </Project>
  ```
  `TreatWarningsAsErrors=true` means **"it builds" = zero warnings**. This is the bar.
- **`Directory.Packages.props`** — central package management (`ManagePackageVersionsCentrally=true`).
  Use the **same versions n8Booking uses** for shared packages — read
  `/Users/home/RiderProjects/n8Booking/Directory.Packages.props` and copy the versions for every
  package we reuse. Add:
  - `Novell.Directory.Ldap.NETStandard` (latest stable 3.x — verify on nuget.org)
  - `Scalar.AspNetCore` (read n8Booking's version)
- **`nuget.config`** — single nuget.org source, same as n8Booking.
- **`.editorconfig`** — copy `/Users/home/RiderProjects/n8Booking/.editorconfig` verbatim (4-space
  indent, `_camelCase` private fields, `IPascalCase` interfaces, etc.).
- **`CopilotDemo.slnx`** — `<Solution>` with `/Applications/`, `/Shared/`, `/Tests/` folders listing
  all six projects (NOT test-only helper projects). Follow n8Booking's `.slnx` format.

### C# hard rules (from Recreo CLAUDE.md — adopt all)
- File-scoped namespaces. Namespace == folder path.
- Primary constructors on services and controllers. Never on records/entities.
- `sealed` on services. Never `sealed` on controllers.
- No `Async` suffix on method names. No `Dto` suffix on types.
- No try/catch in controllers. **Throw from services**; `ExceptionMiddleware` maps exceptions to HTTP.
- HTTP/contract models are `record`, not `class`.
- `CancellationToken ct` is the last parameter on async methods.
- `GlobalUsings.cs` per project for common usings.
- Three UI states everywhere: loading / error / content.

### Doc tone (for CLAUDE.md, README, DEMO, all prose)
- Thorough in reasoning, concise in output. No sycophantic openers or closing fluff.
- **No emojis. No em-dashes.** (README may use a few tasteful section emojis if desired, but prefer clean.)
- Don't guess APIs/flags/package names. Verify by reading code.

## 5. Tech stack

| Layer | Tech |
|-------|------|
| API | ASP.NET Core 10 (`Microsoft.NET.Sdk.Web`), project `CopilotDemo.API` |
| Web | Blazor WebAssembly 10 (`Microsoft.NET.Sdk.BlazorWebAssembly`), project `CopilotDemo.Web` |
| Styling | Tailwind CSS v4 (CSS-first, `@tailwindcss/cli`, built via MSBuild target) |
| Directory | `Novell.Directory.Ldap.NETStandard` (real) + seeded in-memory (default) |
| API docs | OpenAPI (`Microsoft.AspNetCore.OpenApi`) + Scalar (`Scalar.AspNetCore`) at `/docs` |
| Logging | Serilog (console + file), like n8Booking |
| Tests | xUnit + Moq + `Microsoft.AspNetCore.Mvc.Testing` (WebApplicationFactory) + coverlet |

No EF Core, no database, no SignalR, no auth, no Quartz in v1.

## 6. Co-hosting wiring (the finicky part — get this exactly right)

### 6a. `CopilotDemo.API.csproj` (SDK `Microsoft.NET.Sdk.Web`)
- PackageReferences: `Microsoft.AspNetCore.Components.WebAssembly.Server`,
  `Microsoft.AspNetCore.OpenApi`, `Scalar.AspNetCore`, Serilog packages.
- ProjectReferences: `CopilotDemo.Shared.Contracts`, `CopilotDemo.Shared.Directory`, and the Web
  project with **`<ReferenceOutputAssembly>false</ReferenceOutputAssembly>`**:
  ```xml
  <ProjectReference Include="..\CopilotDemo.Web\CopilotDemo.Web.csproj">
    <ReferenceOutputAssembly>false</ReferenceOutputAssembly>
  </ProjectReference>
  ```
- Include the **HotReload workaround target** below.

### 6b. `CopilotDemo.Web.csproj` (SDK `Microsoft.NET.Sdk.BlazorWebAssembly`)
Model on `/Users/home/RiderProjects/n8Booking/Applications/n8.Web/n8.Web.csproj`. Include:
- PackageReferences: `Microsoft.AspNetCore.Components.WebAssembly`,
  `Microsoft.AspNetCore.Components.WebAssembly.DevServer` (`PrivateAssets="all"`).
- ProjectReference: `CopilotDemo.Shared.Contracts` ONLY.
- The **Tailwind build target**:
  ```xml
  <Target Name="BuildTailwind" BeforeTargets="Build" Condition="Exists('node_modules')">
    <Exec Command="npm run css:build" WorkingDirectory="$(MSBuildProjectDirectory)" />
  </Target>
  ```
- The **HotReload + scoped-CSS workaround targets** below.

### 6c. .NET 10.0.102 SDK workarounds (REQUIRED — bake in from the start)
The installed SDK is exactly **10.0.102**. n8Booking carries these workarounds; without them the WASM
does not boot. Add to BOTH csprojs as appropriate (HotReload in both; scoped-CSS in Web). Verify the
hash segment `99zm1jdh75` and version `10.0.102` against the local NuGet cache and adjust if different.

```xml
<!-- WASM HotReload JS module isn't always extracted from NuGet static web assets on 10.0.102. -->
<Target Name="CopyHotReloadModule" AfterTargets="Build" Condition="'$(Configuration)' == 'Debug'">
  <PropertyGroup>
    <_HotReloadSrc>$(NuGetPackageRoot)microsoft.dotnet.hotreload.webassembly.browser\10.0.102\staticwebassets\Microsoft.DotNet.HotReload.WebAssembly.Browser.99zm1jdh75.lib.module.js</_HotReloadSrc>
    <!-- In Web project use $(ProjectDir)wwwroot\...; in API copy under $(OutputPath)\wwwroot\... -->
    <_HotReloadDest>$(ProjectDir)wwwroot\_content\Microsoft.DotNet.HotReload.WebAssembly.Browser\Microsoft.DotNet.HotReload.WebAssembly.Browser.99zm1jdh75.lib.module.js</_HotReloadDest>
  </PropertyGroup>
  <Copy SourceFiles="$(_HotReloadSrc)" DestinationFiles="$(_HotReloadDest)" SkipUnchangedFiles="true" />
</Target>

<!-- Scoped CSS bundle not always copied on 10.0.102 (Web project only). -->
<Target Name="CopyScopedCssBundle" AfterTargets="Build" Condition="Exists('$(IntermediateOutputPath)scopedcss\bundle\CopilotDemo.Web.styles.css')">
  <ItemGroup>
    <_ScopedCssBundle Include="$(IntermediateOutputPath)scopedcss\bundle\CopilotDemo.Web.styles.css" />
  </ItemGroup>
  <Copy SourceFiles="@(_ScopedCssBundle)" DestinationFiles="$(OutputPath)\wwwroot\CopilotDemo.Web.styles.css" SkipUnchangedFiles="true" />
</Target>
```

### 6d. Runtime middleware (in `CopilotDemo.API/Extensions/MiddlewareExtensions.cs`)
Program.cs delegates to extension methods (`builder.AddAppServices()`, `app.UseAppMiddleware()`).
The co-host order, minimal version (drop n8's Quartz/JWT/CORS/SignalR/i18n/CSP-stripe bits):
```csharp
if (app.Environment.IsDevelopment())
    app.UseWebAssemblyDebugging();

app.MapOpenApi();            // OpenAPI doc
app.MapScalarApiReference(); // Scalar UI at /scalar or configure /docs
app.UseSerilogRequestLogging();
app.UseMiddleware<ExceptionMiddleware>();
app.UseBlazorFrameworkFiles();
app.UseStaticFiles();
app.MapControllers();
app.MapFallbackToFile("index.html");   // client routes survive refresh
```
Add a couple of standard security headers (X-Content-Type-Options nosniff, Referrer-Policy) and a
`/health` endpoint. Keep it lean.

## 7. Contracts (`CopilotDemo.Shared.Contracts`, zero deps)

All `record`. File-scoped namespace `CopilotDemo.Shared.Contracts`.

```csharp
public record DirectoryUser(
    string Id,                 // objectGUID or seeded guid
    string UserName,           // sAMAccountName
    string DisplayName,
    string Email,
    string JobTitle,
    string Department,
    string? PhoneNumber,
    string? OfficeLocation,
    bool Enabled,
    IReadOnlyList<string> Groups);

public record DirectoryGroup(string Id, string Name, string? Description);

public record UserQuery
{
    public string? Search { get; init; }      // matches name/email/username (case-insensitive)
    public string? Department { get; init; }   // exact-ish filter
    public int Page { get; init; } = 1;        // 1-based
    public int PageSize { get; init; } = 20;   // clamp 1..100
}

public record PagedResult<T>(IReadOnlyList<T> Items, int Page, int PageSize, int TotalCount)
{
    public int TotalPages => PageSize == 0 ? 0 : (int)Math.Ceiling(TotalCount / (double)PageSize);
}
```

## 8. Directory abstraction (`CopilotDemo.Shared.Directory`, server-only)

```csharp
public interface IDirectoryService
{
    Task<PagedResult<DirectoryUser>> SearchUsersAsync(UserQuery query, CancellationToken ct);
    Task<DirectoryUser?> GetUserAsync(string id, CancellationToken ct);
    Task<IReadOnlyList<string>> GetDepartmentsAsync(CancellationToken ct); // for filter dropdown
}
```

- **`DirectoryOptions`** bound from config section `Directory`:
  ```
  Directory:Provider        = "InMemory" | "Ldap"   (default InMemory)
  Directory:Ldap:Host, Port, UseSsl, BaseDn, BindDn, BindPassword, UserFilter
  ```
- **`InMemoryDirectoryService` (`sealed`)** — default. Seeds **~40 realistic users** across ~6
  departments (Engineering, Sales, Marketing, HR, Finance, Operations) and ~8 groups
  (e.g. Domain Users, Engineering, Leadership, All Staff, VPN Users...). Realistic names, titles,
  emails (`first.last@contoso.com`), phone/office, a few disabled accounts. Deterministic seed data in
  a static file (`SeedData.cs`). Implements search (case-insensitive substring over
  displayName/email/userName), department filter, paging, get-by-id, distinct departments.
- **`LdapDirectoryService` (`sealed`)** — uses `Novell.Directory.Ldap.NETStandard`. Connects with
  options, binds, runs an LDAP search with paging/filter, maps entries -> `DirectoryUser`
  (sAMAccountName, displayName, mail, title, department, telephoneNumber, physicalDeliveryOfficeName,
  userAccountControl for Enabled, memberOf -> group CNs). Wrap LDAP exceptions into a clear
  `DirectoryException` so `ExceptionMiddleware` can map to 502/503. Document required AD attributes.
- **`ServiceCollectionExtensions.AddDirectory(config)`** — binds options, registers the provider
  selected by `Directory:Provider` as `IDirectoryService` (singleton for in-memory, scoped for ldap).

## 9. API surface (`CopilotDemo.API`)

`UsersController` (primary constructor injects `IDirectoryService`), routes under `/api/users`:
- `GET /api/users?search=&department=&page=&pageSize=` -> `PagedResult<DirectoryUser>`
- `GET /api/users/{id}` -> `DirectoryUser` (404 if missing — throw `NotFoundException` from nowhere;
  controller returns `NotFound()` only via a thrown exception mapped by middleware, OR returns
  `Results.NotFound()`. Keep it simple: return 404 when service returns null.)
- `GET /api/users/departments` -> `string[]`

`ExceptionMiddleware` maps unhandled exceptions to ProblemDetails JSON (500; `DirectoryException` ->
502). OpenAPI annotations on actions. Serilog configured in Program.cs (console + rolling file under
`logs/`). Scalar API reference exposed at `/docs` (or `/scalar`).

## 10. Blazor UI (`CopilotDemo.Web`)

Use the `frontend-design` skill's principles. This must look intentional, not generic-AI.

**Pages:**
- `Home` (`/`) — short hero explaining what CopilotDemo is + a "Browse the directory" CTA + small
  stats (total users, departments). Clean.
- `Users` (`/users`) — the core screen:
  - Top bar: search input (debounced, live), department filter dropdown, result count.
  - **User table/grid**: initials avatar (color from hash of name), Display Name, Job Title,
    Department (as a chip), Email. Sortable by name/department. Rows are keyboard-focusable + clickable.
  - **Detail drawer/panel** (slides in on row click): large avatar, all attributes, enabled/disabled
    badge, group memberships as chips, close button. Accessible (focus trap, Esc to close).
  - **States**: loading skeleton rows, empty state ("No users match"), error state (retry button).
  - **Pagination** control (prev/next + page X of Y) wired to the API.
- Responsive (table collapses to cards on mobile). Light/dark theme toggle in the nav
  (`ThemeService` + a `data-theme`/class on `<html>`, persisted to localStorage via JS interop).

**Services:**
- `DirectoryApiClient` (typed `HttpClient`, base address = host) — `SearchUsers`, `GetUser`,
  `GetDepartments`. Returns Contracts records. The page calls the client; components never call
  `HttpClient` directly.
- `ThemeService` — toggle + persist theme.

**Tailwind v4 setup** (`Styles/app.css`):
```css
@import "tailwindcss";

@source "../Pages/";
@source "../Components/";
@source "../Layout/";
@source "../wwwroot/";

@theme {
  --color-brand-50:  #eef6ff;
  --color-brand-500: #2563eb;   /* pick a tasteful palette, not default blue-500 only */
  --color-brand-600: #1d4ed8;
  --color-brand-700: #1e40af;
}
```
- `package.json` with scripts `css:build` / `css:watch` using `@tailwindcss/cli` (input
  `./Styles/app.css`, output `./wwwroot/css/app.css`), devDeps `@tailwindcss/cli` + `tailwindcss` v4.
- `wwwroot/index.html` modeled on n8's: `<base href="/" />`, `<link href="css/app.css">`,
  `<link href="CopilotDemo.Web.styles.css">`, `#app` root, `_framework/blazor.webassembly.js`,
  a clean pre-render loading splash. No leaflet/stripe.
- Commit a built `wwwroot/css/app.css` so the app renders even before `npm install` runs (the build
  target only runs when `node_modules` exists). Note: run `npm install` once during the build phase.

## 11. Tests

- **`CopilotDemo.Shared.Directory.Tests`** (xUnit): `InMemoryDirectoryService` — search is
  case-insensitive and matches name/email/username; department filter; paging math (page/size/total/
  totalPages); get-by-id hit + miss; departments distinct + sorted; disabled users included. Options
  binding selects the right provider.
- **`CopilotDemo.API.Tests`** (xUnit + WebApplicationFactory): `GET /api/users` returns 200 + seeded
  users; `?search=` narrows results; `?page=&pageSize=` pages; `GET /api/users/{id}` 200 + 404;
  `GET /api/users/departments` returns list; **`GET /` (or unknown client route) returns the WASM
  `index.html`** (co-host fallback smoke test); `/health` returns healthy.
- `dotnet test` must be **green**. Add `coverlet.collector` to test projects.

## 12. Docs

### CLAUDE.md (Recreo style — terse)
Sections: title + one-liner, Approach (bullets), Stack at a glance (table), Run (commands), Hard rules
(the C# rules from §4), Structure (tree), Directory providers (how to switch InMemory<->Ldap). Point
to README for the demo. No emojis, no em-dashes.

### .github/copilot-instructions.md
Same conventions as CLAUDE.md, phrased for GitHub Copilot: project overview, structure, the C# hard
rules, "build = zero warnings", how to run, how to add an endpoint/page, testing expectations.

### README.md (the public face — make it excellent)
- Title + one-line tagline + badges (build status placeholder, .NET 10, License MIT).
- Hero screenshot placeholder (`docs/screenshot.png` — the verify phase will produce a real one).
- "What is this" (2-3 sentences) + the AI-demo purpose, linking `DEMO.md`.
- Features list. Architecture (short prose + the structure tree + a note on co-hosted WASM).
- Quickstart: `git clone`, `dotnet run --project Applications/CopilotDemo.API`, open the URL. Note it
  runs zero-config on seeded in-memory data.
- "Connecting a real Active Directory" — the `Directory:Provider=Ldap` config block + required AD
  attributes.
- Tech stack table. Project structure. Running tests. Tailwind dev (`npm run css:watch`).
- Contributing (link templates), License.

### DEMO.md (the timeline presentation — presenter runbook)
A minute-marked timeline. Intro (what the audience will see), Setup-before-the-demo, then **acts**,
each with: the exact prompt to give the AI, what to expect, talking points, rough timing. A summary
timeline table at the top. Acts:
1. **Build a feature** — e.g. "Add a Groups page that lists directory groups with member counts"
   (new contract + service method + endpoint + Blazor page + nav link). ~8 min.
2. **Document** — "Add XML doc comments to the public API and generate a README API section." ~4 min.
3. **Debug** — a realistic bug (e.g. paging off-by-one or case-sensitive search) found and fixed via
   systematic debugging. ~6 min.
4. **Test** — "Add unit + integration tests for the Groups feature (TDD)." ~6 min.
5. **Extend** — "Switch from in-memory to a live LDAP server via config" OR "Add CSV export of the
   filtered user list." ~6 min.
6. **Review & polish** — run `/code-review`, `/duck`, security review; show AI triaging findings. ~5 min.
Close with talking points on what was demonstrated. Total ~35-40 min.

## 13. GitHub repo

- Create **public** `nathan5580/CopilotDemo` (gh authenticated as nathan5580).
- `.github/workflows/ci.yml`: on push/PR to main — setup .NET 10, `dotnet restore`, `dotnet build -c
  Release` (zero warnings), `dotnet test`. Node step for Tailwind if needed (or rely on committed css).
- `.github/dependabot.yml`: nuget + npm + github-actions, weekly.
- Issue templates (bug_report, feature_request, config.yml) + pull_request_template.md — model on
  n8Booking's `.github/`, trimmed.
- LICENSE: MIT, 2026 nathan5580.

## 14. Definition of done & sequencing

1. `dotnet build -c Release` — **0 errors, 0 warnings** (TreatWarningsAsErrors).
2. `dotnet test` — all green.
3. App runs: `dotnet run --project Applications/CopilotDemo.API` serves the WASM, `GET /api/users`
   returns seeded JSON, and the Users page **renders in a browser** (verified with a screenshot).
4. Only AFTER 1-3 are green locally and committed: create the public GitHub repo and push.
   A demo repo must not be born broken.

## 15. Commands (reference)

```bash
# build / test
dotnet build CopilotDemo.slnx -c Release
dotnet test  CopilotDemo.slnx

# run (serves API + WASM on one origin)
dotnet run --project Applications/CopilotDemo.API

# tailwind (from Applications/CopilotDemo.Web)
npm install
npm run css:build     # one-shot, minified
npm run css:watch     # during UI dev
```
