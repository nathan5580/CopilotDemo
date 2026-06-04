# DEMO.md - Presenter Runbook

A live demonstration of building, documenting, debugging, testing, and reviewing real code with an
AI assistant (Claude Code or GitHub Copilot), using CopilotDemo as the playground. The app is a
co-hosted Blazor WebAssembly + ASP.NET Core 10 directory browser. It runs zero-config on seeded
in-memory data, so nothing external has to be online for the demo to work.

Total runtime: about 35 to 40 minutes across six acts.

## Timeline at a glance

| #  | Act                | What the AI does                                                              | Time   |
|----|--------------------|------------------------------------------------------------------------------|--------|
| 0  | Setup              | App running, tests green, editor open (done before the audience arrives)      | -      |
| 1  | Build a feature    | Add a Groups page: contract usage, service method, endpoint, Blazor page, nav | ~8 min |
| 2  | Document           | XML doc comments on the new API plus a README API section                     | ~4 min |
| 3  | Debug              | Reproduce and fix a seeded search/paging bug via systematic debugging         | ~6 min |
| 4  | Test               | Unit plus integration tests for the Groups feature, test-first                | ~6 min |
| 5  | Extend             | Switch the directory provider from in-memory to live LDAP by config alone     | ~6 min |
| 6  | Review and polish  | Run /code-review, /duck, and a security pass; AI triages findings             | ~5 min |
|    | Close              | Recap of what was demonstrated                                                | ~3 min |

## What the audience will see

The point is not that an AI can write code. The point is that it works *inside an existing codebase's
conventions* and across the whole loop: build, document, debug, test, extend, review. CopilotDemo has
hard rules baked in (see CLAUDE.md and `.github/copilot-instructions.md`):

- File-scoped namespaces that match the folder path.
- Primary constructors on services and controllers, `sealed` on services.
- No `Async` suffix on methods, no `Dto` suffix on types.
- HTTP and contract models are `record`, not `class`.
- Controllers never `try/catch`; services throw and `ExceptionMiddleware` maps the exception to HTTP.
- `CancellationToken ct` is the last parameter on async methods.
- `TreatWarningsAsErrors=true`, so "it builds" means zero errors and zero warnings.

By the end the audience should believe two things: the AI respects those rules without being reminded
on every prompt, and a human stays in the loop reviewing every change. Each act ends with a quick
build or test run so the audience sees green, not just generated text.

## Setup before the demo

Do all of this before anyone is watching. None of it is interesting to present live.

1. Clone and restore.
   ```bash
   git clone https://github.com/nathan5580/CopilotDemo.git
   cd CopilotDemo
   dotnet restore CopilotDemo.slnx
   ```
2. Build clean and run the full test suite once. Confirm both are green.
   ```bash
   dotnet build CopilotDemo.slnx -c Release
   dotnet test  CopilotDemo.slnx
   ```
3. Start the app and leave it running. It serves the API and the WASM client on one origin.
   ```bash
   dotnet run --project Applications/CopilotDemo.API
   ```
   Open `http://localhost:5179` in a browser. Visit Home (live stats), then Directory (`/users`).
   Click a row to open the detail drawer and show the group-membership chips. Open the API reference
   at `http://localhost:5179/docs` (Scalar). Hit `http://localhost:5179/health` to show it returns
   `{"status":"healthy"}`.
4. (Optional, for the Tailwind build) run `npm install` once inside `Applications/CopilotDemo.Web` so
   the MSBuild Tailwind target can rebuild CSS. A pre-built `wwwroot/css/app.css` is already committed,
   so the app renders even without this step.
5. Have the editor open with these files visible in tabs so you can narrate from them:
   - `Shared/CopilotDemo.Shared.Contracts/DirectoryGroup.cs`
   - `Shared/CopilotDemo.Shared.Directory/IDirectoryService.cs`
   - `Shared/CopilotDemo.Shared.Directory/InMemoryDirectoryService.cs`
   - `Shared/CopilotDemo.Shared.Directory/SeedData.cs`
   - `Applications/CopilotDemo.API/Controllers/UsersController.cs`
   - `Applications/CopilotDemo.Web/Pages/Users.razor`
   - `Applications/CopilotDemo.Web/Layout/NavMenu.razor`
6. Have a second terminal ready for `dotnet build` / `dotnet test`, and a git working tree that is
   clean so each act's diff is easy to read (`git status`, `git diff`).

A note on the seed data the audience will keep seeing: `SeedData.cs` defines eight groups
(All Staff, Domain Users, Leadership, Engineering, Sales, Marketing, VPN Users, Finance Approvers)
and roughly 40 users across six departments, with `Groups` listed on each `DirectoryUser`. Act 1
turns that existing group data into a real feature.

---

## Act 1 - Build a feature (about 8 minutes)

Goal: add a Groups page that lists every directory group with how many users belong to it. This
touches every layer, which is exactly the point: contract, service, endpoint, Blazor page, nav link.

Set the scene first. Open `DirectoryGroup.cs` and `SeedData.cs`. Point out that the group records and
the per-user `Groups` list already exist, but nothing surfaces them. The `IDirectoryService` interface
has `SearchUsers`, `GetUser`, and `GetDepartments`, and `UsersController` exposes those at `/api/users`.
We are going to add a parallel slice.

### Prompt to give the AI

> Add a Groups feature to CopilotDemo. The seed data already has `SeedData.Groups` (a list of
> `DirectoryGroup`) and each `DirectoryUser` carries a `Groups` list of group names. I want:
> 1. A new contract record `GroupSummary(string Id, string Name, string? Description, int MemberCount)`
>    in `CopilotDemo.Shared.Contracts`.
> 2. A new method on `IDirectoryService`: `Task<IReadOnlyList<GroupSummary>> GetGroups(CancellationToken ct)`,
>    implemented in `InMemoryDirectoryService` (member count = number of seeded users whose `Groups`
>    contains the group name, case-insensitive) and in `LdapDirectoryService` (derive groups and counts
>    from the users it already queries; wrap failures in `DirectoryException`).
> 3. A new endpoint `GET /api/users/groups` on `UsersController` returning `IReadOnlyList<GroupSummary>`,
>    with the same OpenAPI annotations style as the existing actions.
> 4. A Blazor page `Groups.razor` at `/groups` that fetches via `DirectoryApiClient`, shows the three UI
>    states (loading skeleton, error with retry, content), and renders each group as a card with name,
>    description, and member count.
> 5. A nav link to Groups in `NavMenu.razor`.
> Follow the project's conventions exactly: file-scoped namespaces, primary constructors, sealed
> services, records for contracts, no `Async` suffix, `CancellationToken ct` last, throw from services.
> Build must stay at zero warnings.

### What to expect

- A new `GroupSummary.cs` in `Shared/CopilotDemo.Shared.Contracts` as a `record`.
- A new method on `IDirectoryService` and matching implementations in both providers. Watch that the
  in-memory version uses `StringComparer.OrdinalIgnoreCase` like the existing `GetDepartments` does,
  and that the LDAP version reuses its `QueryUsers` path and wraps errors in `DirectoryException`.
- A `GetGroups` action on `UsersController` added beside `SearchUsers` / `GetDepartments`, with
  `[ProducesResponseType]` annotations matching the existing actions.
- A new `GetGroups` method on `DirectoryApiClient` hitting `api/users/groups`.
- `Groups.razor` with a `@page "/groups"` directive and the loading / error / content states, reusing
  existing components like `ErrorState` and a skeleton, consistent with `Users.razor`.
- A `Groups` `NavLink` added to `NavMenu.razor` next to Home and Directory.

### Talking points

- Notice it added the method to the interface *and* both providers, not just the one we run. The
  abstraction is honored, so the LDAP path stays compilable. That is a codebase-shaped change, not a
  snippet.
- It did not put the new logic in the controller. The controller stays thin and just calls the service,
  matching the throw-from-service rule.
- The new page mirrors the structure of `Users.razor`: three states, fetch through the typed client,
  never touching `HttpClient` directly.

### Land it

```bash
dotnet build CopilotDemo.slnx -c Release
```
Then refresh the browser, click the new Groups nav link, and show the group cards with member counts.
Member counts should be sensible: All Staff and Domain Users near the full user count, the smaller
groups proportionally fewer. Keep this branch; Act 4 writes its tests.

---

## Act 2 - Document (about 4 minutes)

Goal: show the AI writing documentation that matches the house tone, not generic filler. The existing
code already has thorough XML docs (look at `UsersController.cs` and `LdapDirectoryService.cs` for the
bar). The new Groups code from Act 1 is the natural target.

### Prompt to give the AI

> Add XML doc comments to everything we added in the Groups feature: the `GroupSummary` record (a
> `<summary>` and a per-parameter `<param>` note, especially explaining that `MemberCount` is derived,
> not stored), the new `IDirectoryService.GetGroups` method, both provider implementations, and the
> new `UsersController.GetGroups` action. Match the existing doc style in `UsersController.cs` and
> `LdapDirectoryService.cs`: thorough but concise, no emojis, no em-dashes. Then add a short
> "Groups" subsection to the API section of README.md documenting `GET /api/users/groups`, its
> response shape, and an example, in the same format as the other endpoints.

### What to expect

- `<summary>` blocks and `<param>`/`<returns>` tags on the new members, with `<see cref="..."/>`
  cross-references like the existing docs use.
- A README API subsection describing `GET /api/users/groups`, the `GroupSummary` JSON shape, and a
  small example response. No marketing language.

### Talking points

- The AI read the neighbors and copied the tone: cross-referenced `<see cref>` tags, explanatory prose
  about *why* (member count is computed from user memberships), not just restating the type name.
- Documentation lives next to the code and in the README, so it survives. This is a habit the AI can
  enforce on every change, which is hard to keep up by hand.

### Land it

```bash
dotnet build CopilotDemo.slnx -c Release
```
Doc comments must not introduce warnings (bad `<see cref>` targets warn under our settings). A clean
build is the proof.

---

## Act 3 - Debug (about 6 minutes)

Goal: demonstrate systematic debugging, not guess-and-check. Introduce a realistic, believable bug,
let the audience see it fail, then have the AI find the root cause from a failing test before touching
the fix.

Set it up live so the audience trusts it is real. Open `InMemoryDirectoryService.cs` and break the
case-insensitive search. Change the search filter from:

```csharp
u.DisplayName.Contains(term, StringComparison.OrdinalIgnoreCase) ||
u.Email.Contains(term, StringComparison.OrdinalIgnoreCase) ||
u.UserName.Contains(term, StringComparison.OrdinalIgnoreCase)
```

to use the default, culture-and-case-sensitive overload instead:

```csharp
u.DisplayName.Contains(term) ||
u.Email.Contains(term) ||
u.UserName.Contains(term)
```

Rebuild and show the failure two ways: in the browser, type `OLIVIA` into the Directory search and the
results vanish; in the terminal, `dotnet test` now fails `Search_ByDisplayName_IsCaseInsensitive` in
`InMemoryDirectoryServiceTests`.

### Prompt to give the AI

> Search on the Directory page used to be case-insensitive but now returns nothing when I type a name
> in a different case (for example `OLIVIA` finds no one). The unit test
> `Search_ByDisplayName_IsCaseInsensitive` in `InMemoryDirectoryServiceTests` is failing. Debug this
> systematically: find the root cause, explain what is wrong before changing anything, then fix it so
> search is case-insensitive across display name, email, and user name again. Do not weaken the test.

### What to expect

- The AI inspects the failing test and `SearchUsers` in `InMemoryDirectoryService`, identifies that
  `string.Contains(term)` is case-sensitive while the test expects `OrdinalIgnoreCase`, and explains
  that root cause before editing.
- The fix restores the `StringComparison.OrdinalIgnoreCase` overload on all three `Contains` calls.
- It points out the LDAP provider was not affected (it filters server-side), so the bug was
  in-memory-provider-specific.

### Talking points

- The order matters: reproduce, locate, explain, then fix. The failing test is the oracle. The AI did
  not just slap `ToLower()` everywhere, which would have been a worse fix (allocations, culture bugs).
- The fix is the minimal correct change and the original test stays untouched, so the test still proves
  the behavior.

### Land it

```bash
dotnet test CopilotDemo.slnx
```
Back to green. Re-run the `OLIVIA` search in the browser to show it works.

---

## Act 4 - Test (about 6 minutes)

Goal: test-first coverage for the Groups feature from Act 1. The project has two test projects with
established patterns to follow: `CopilotDemo.Shared.Directory.Tests` (unit, see
`InMemoryDirectoryServiceTests`) and `CopilotDemo.API.Tests` (integration over a real host via
`DirectoryApiFactory`, see `UsersEndpointTests` and `CoHostFallbackTests`).

Open `InMemoryDirectoryServiceTests.cs` and `UsersEndpointTests.cs` so the audience sees the existing
style: assertions derive expectations from `SeedData` rather than hard-coding numbers, so they survive
seed changes.

### Prompt to give the AI

> Add tests for the Groups feature, test-first where practical. In
> `CopilotDemo.Shared.Directory.Tests`, add unit tests for `InMemoryDirectoryService.GetGroups`:
> it returns one entry per seeded group, member counts equal the number of seeded users whose `Groups`
> contains the group name (case-insensitive), and a group nobody belongs to reports zero. Derive the
> expected counts from `SeedData` the way `InMemoryDirectoryServiceTests` already derives its
> expectations, do not hard-code numbers. In `CopilotDemo.API.Tests`, add an integration test that
> `GET /api/users/groups` returns 200 and the same set of groups with matching counts, using the
> existing `DirectoryApiFactory` and the `[Collection(DirectoryApiCollection.Name)]` pattern.

### What to expect

- New unit tests in the `Directory.Tests` project covering the seeded groups, derived counts, and the
  zero-member case, computing expectations from `SeedData.Groups` and `SeedData.Users`.
- A new integration test in the API test project that reuses `DirectoryApiFactory` and the shared
  collection fixture, asserting both status and payload shape.
- xUnit `[Fact]`/`[Theory]`, `sealed` test classes, the same naming style as the neighbors.

### Talking points

- The tests mirror the existing convention of deriving expectations from `SeedData`, so adding a group
  later does not break them. The AI inferred that convention from the existing tests rather than
  hard-coding `8`.
- The integration test exercises the real co-hosted host through `WebApplicationFactory`, not a mock,
  so it proves controller wiring, query binding, and JSON shape end to end.

### Land it

```bash
dotnet test CopilotDemo.slnx
```
All green, with the new tests visible in the run summary.

---

## Act 5 - Extend (about 6 minutes)

Goal: show that the in-memory-versus-LDAP swap the architecture promised actually works, and is a pure
configuration change with no code edits. This pays off the abstraction the audience has watched us
honor in every act.

Open `DirectoryOptions.cs`, `ServiceCollectionExtensions.cs`, and `appsettings.json`. Point out the
`Directory:Provider` switch and that `AddDirectory` registers `InMemoryDirectoryService` (singleton)
or `LdapDirectoryService` (scoped) based on it. The whole app, controller and UI included, only ever
sees `IDirectoryService`.

### Prompt to give the AI

> Show me exactly how to switch CopilotDemo from the in-memory provider to a live LDAP / Active
> Directory server without changing any code. Walk through the `Directory` config section that
> `DirectoryOptions` and `LdapOptions` bind to: which keys are required for `Provider=Ldap`, what a
> realistic `appsettings.Development.json` block looks like (host, port, useSsl, baseDn, bindDn,
> bindPassword, userFilter), and which Active Directory attributes `LdapDirectoryService` maps onto
> each `DirectoryUser` field. Then explain how `ServiceCollectionExtensions.AddDirectory` picks the
> provider, and what would change at runtime (provider lifetime, error mapping) versus what would not
> (the controller, the API client, the pages). Do not change any C# code.

### What to expect

- A concrete `Directory` config block setting `Provider` to `Ldap` and filling the `Ldap` subsection,
  matching the `LdapOptions` property names exactly (`Host`, `Port`, `UseSsl`, `BaseDn`, `BindDn`,
  `BindPassword`, `UserFilter`).
- A clear mapping table from AD attributes to `DirectoryUser` fields, which the AI can read straight
  out of the `<remarks>` on `LdapDirectoryService` (objectGUID to Id, sAMAccountName to UserName,
  displayName to DisplayName, mail to Email, title to JobTitle, department to Department,
  telephoneNumber to PhoneNumber, physicalDeliveryOfficeName to OfficeLocation, userAccountControl to
  Enabled, memberOf to Groups).
- An explanation that `AddDirectory` switches on `DirectoryOptions.Provider`, registering the LDAP
  service as scoped (fresh connection per request), and that `DirectoryException` is what surfaces as a
  502 when the server is unreachable. Nothing above `IDirectoryService` changes.

### Talking points

- One config key flips the entire data source. Every consumer depends on the interface, not the
  implementation, so none of them change. This is the dependency-inversion payoff made tangible.
- Because the in-memory provider is the default, the repo stays zero-config and the demo never depends
  on a live AD being reachable. The LDAP path is real code with real error handling, just not the
  default.
- If you have a test LDAP server reachable, you can set the keys and restart to show it live. If not,
  this stays a walkthrough; do not gamble on network access during a presentation.

### Land it

If you edited config, restart and show the Directory page still works against whatever provider is set.
If you only walked through it, revert any config edit so the repo stays on `InMemory`.

---

## Act 6 - Review and polish (about 5 minutes)

Goal: close the loop by having the AI review its own work and triage the findings, with a human
deciding what to act on. This is the most important act for credibility: it shows the AI is a
collaborator under review, not an unchecked code generator.

### Prompts to give the AI

Run these in sequence, narrating the output of each:

> /code-review

> /duck

> /security-review

### What to expect

- `/code-review` surfaces correctness and simplification findings on the Groups diff (for example,
  whether member-count computation is efficient, whether the new page handles all three states, naming
  consistency with `Users.razor`).
- `/duck` runs the rubber-duck checklists (accessibility, performance, and so on) against the new page
  and flags anything like missing aria labels, focus order, or empty-state handling.
- The security pass confirms the surface is read-only with no auth in v1 (a stated, intentional scope
  decision), checks the LDAP filter escaping in `LdapDirectoryService` (it already escapes RFC 4515
  special characters), and confirms no secrets are committed.

### Talking points

- The value is the triage, not the raw list. Walk through one or two findings and decide out loud:
  accept this one and have the AI apply it, dismiss that one with a reason (no auth is a documented v1
  scope choice, not an oversight). The human owns the call.
- Point at the existing safeguards the review confirms rather than invents: `ExceptionMiddleware`
  already maps `DirectoryException` to 502, the LDAP service already escapes filter input, the security
  headers (`X-Content-Type-Options`, `Referrer-Policy`) are already set in `MiddlewareExtensions`.
- If you apply a finding, rebuild and stay green so the audience sees the loop close.

### Land it

```bash
dotnet build CopilotDemo.slnx -c Release
dotnet test  CopilotDemo.slnx
```
End on green.

---

## Closing talking points (about 3 minutes)

Recap what the audience just watched, tied to the artifacts on screen:

- One feature went through the entire lifecycle in one sitting: built across five layers (contract,
  interface, two providers, endpoint, API client, page, nav), documented, debugged, tested, and
  reviewed.
- The AI worked *inside* this codebase's conventions without being reminded each time: file-scoped
  namespaces, primary constructors, sealed services, records for contracts, throw-from-service,
  `CancellationToken ct` last, and zero-warning builds. It read the neighboring code and matched it.
- The abstraction held up under change: swapping the in-memory provider for live LDAP is config only,
  because every consumer depends on `IDirectoryService`, never a concrete provider.
- A human stayed in the loop the whole time. Every act ended with a real build or test run, and Act 6
  showed the AI's output going through review and triage rather than landing unchecked.
- The repo is still zero-config and still green. Anyone can clone it, run
  `dotnet run --project Applications/CopilotDemo.API`, and reproduce everything shown here.

Suggested next prompts to mention as where a team would go from here: add authentication (a deliberate
v1 omission), add CSV export of the filtered user list, or wire a real CI gate so the zero-warning,
all-green bar is enforced on every pull request. The same loop applies to each.
