# Easy_Learn Architecture, Structure & Optimization Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Restructure Easy_Learn from a four-project monolith into a layered, testable .NET 10 solution, and remove the correctness, security and performance defects found in the code audit.

**Architecture:** Target is a hexagonal-ish layering: `Domain` (entities/enums) ← `Application` (DTOs, validators, service interfaces, use cases) ← `Infrastructure` (EF Core, repositories, migrations, email/JWT adapters) ← `WebApi` (controllers, composition root) and `UI` (MVC BFF consuming the API over HTTP). The UI never references backend projects; the API contract is the only coupling.

**Tech Stack:** .NET 10, ASP.NET Core MVC + Web API, EF Core 10 (SQL Server), ASP.NET Core Identity, JWT Bearer, AutoMapper 16, FluentValidation 12, Serilog, SignalR, NSwag/Kiota, xUnit + FluentAssertions + WebApplicationFactory + Testcontainers.

**Spec:** No separate spec document. §1 is the evidence base, produced by three parallel codebase audits (Data, WebApi, UI) with file/line references.

## Global Constraints

- Target framework stays `net10.0`; SQL Server stays the database.
- `Easy_Learn.UI` must never get a `ProjectReference` to `Data`, `Infrastructure`, `Application` or `WebApi`.
- No secret (SQL password, JWT key, SMTP password, seeded password hash) may remain in source control.
- The public API contract is preserved while restructuring; breaking changes require a versioned route or a UI update in the same PR.
- Every structural change lands only after the tests for the touched behavior exist and pass.
- Persian UI copy stays Persian; code, identifiers, comments-in-code and commit messages stay English.
- No new dependency without a task that justifies it.

## Review Focus

These are the failure modes a reasonable user would expect the software to handle, and which the current code does not:

1. **Ownership bypass on mutating endpoints** — `CommentController.Verify` is `[Authorize]`-only and `CommentService.Verify` does no role/ownership check; `AnswerQuestionController.Update/Delete` never receive the owning user. Expected: only the owner or a moderator can mutate.
2. **Orphaned data on delete** — every FK is `DeleteBehavior.NoAction`; deleting a user/course silently leaves children. Expected: an explicit cascade-or-soft-delete policy.
3. **Requests that hang under load** — no `CancellationToken` anywhere, `Task.Result` in UI controllers, synchronous `SmtpClient.Send` on the request thread. Expected: cooperative cancellation and truly async I/O.
4. **Failures reported as success** — controllers return `Ok()` even when the service returns `SuccessFul = false`. Expected: 4xx/5xx with ProblemDetails.
5. **Impersonation through hubs** — hubs have no `[Authorize]` and take the JWT as a method parameter from JS. Expected: authenticated hub connections and server-side identity.
6. **Secrets and TLS** — credentials committed in `appsettings*.json`, and the UI disables certificate validation in production error reporting.

---

## 1. Structural Diagnosis

| Area | Severity | Evidence |
|---|---|---|
| No layer boundaries | P0 | All business logic, DTOs, validators, repositories, migrations live in `Easy_learn.WebApi`; entities in `Easy_Learn.Data` |
| No test projects | P0 | `Easy_Learn.sln` has no `*Tests*`; any refactor is blind |
| Data model under-specified | P0 | no `HasMaxLength`, no enums, `DeleteBehavior.NoAction` everywhere, missing indexes (`Easy_LearnDbContext.cs:38-41`) |
| Auth/authorization holes | P0 | `CommentController.cs:77`, `AnswerQuestionController.cs:35`, hubs without `[Authorize]` (`Hubs/CommentHub.cs:12`) |
| Committed secrets | P0 | `appsettings.json` L3/L37/L41-45 (DB, JWT, SMTP); seed hash `Easy_LearnDbContext.cs:72-77` |
| UI contract drift | P1 | 6,080-line checked-in `ServiceClient.cs`, `easylearn.nswag:2` runtime `Net70`, `:97` output null, no regeneration pipeline |
| Duplicated cross-cutting code | P1 | 80 copies of the Bearer-header line across 17 UI files; 13 duplicated service-side validator instantiations |
| Sync-over-async / blocking I/O | P1 | `CourseController.cs:35,40` `.Result`; `MessageSender.cs:38` `client.Send(...)` inside `SendEmailAsync` |
| Query inefficiency | P1 | in-memory paging `UserService.cs:101-120`; N+1 saves `CourseService.cs:44-51`; 9 sequential dashboard queries `TeacherDashboardService.cs:43-58`; unbounded lists in `CourseRepository.cs:77-152` |
| Tracking by default | P1 | `GenericRepository.cs:21`, `CourseRepository.cs:73,91,111,129`, `VideoRepository.cs:20` |
| God classes | P2 | `UserManagementService.cs` 364, `CommentService.cs` 311, `TeacherDashboardService.cs` 276, `TeacherController.cs` (UI) 582 |
| Mixed time base | P2 | `DateTime.Now` 17× in services vs `UtcNow` in `AuditService` |

---

## 2. Target Architecture

```
Browser
  │
  ├─ Easy_Learn.UI            (MVC BFF, cookie auth, SignalR hubs)
  │      │  OpenAPI-generated typed client (build-time), DelegatingHandler attaches JWT
  │      ▼
  ├─ Easy_learn.WebApi        (controllers, middleware, Program.cs = composition root)
  │      │
  │      ▼
  ├─ Easy_Learn.Application   (DTOs, validators, interfaces, use cases, mapping)
  │      │
  │      ▼
  ├─ Easy_Learn.Domain        (entities, enums, domain rules)
  │      ▲
  ├─ Easy_Learn.Infrastructure(EF Core DbContext + configurations, repositories, UoW,
  │                            migrations, email, JWT, seeding)
  │
  └─ Easy_Learn.Contracts     (OPTIONAL: shared DTOs, only if OpenAPI generation is rejected)

tests/
  Easy_Learn.Domain.Tests, Easy_Learn.Application.Tests,
  Easy_Learn.Infrastructure.Tests, Easy_Learn.WebApi.Tests, Easy_Learn.UI.Tests
```

Dependency rule: `Domain` depends on nothing; `Application → Domain`; `Infrastructure → Application, Domain`; `WebApi → Application, Infrastructure`; `UI → Contracts/OpenAPI only`.

**Staging decision:** the full split is the target. If the team is one or two people, Stages 1–2 (tests + `Application` extraction + Data hardening) already remove 80% of the risk; extracting `Domain`/`Infrastructure` can stop there. Stage 3 is marked P2.

---

## 3. Execution Waves

| Wave | Phases | Outcome | Rough effort |
|---|---|---|---|
| W1 – Stop the bleeding | 0 (partial), 6 | secrets out of source, TLS, hubs, CORS, sync-over-async | 2–4 days |
| W2 – Safety net | 0, 7 | tests + CI + analyzers, baseline green | 3–5 days |
| W3 – Foundation | 2, 3, 4 | model hardening, pipeline, DelegatingHandler, UoW | 2–3 weeks |
| W4 – Architecture | 1 | layer extraction, service decomposition | 2–4 weeks |
| W5 – Optimization | 5 | query and HTTP hot paths, caching, pagination | 1–2 weeks |

---

## Phase 0: Safety Net

**Exit criteria:** `dotnet build` and `dotnet test` run in CI; at least one test per layer; the warning count is recorded.

### Task 0.1: Add test projects
**Priority:** P0 · **Files:** Create `tests/Easy_Learn.WebApi.Tests/Easy_Learn.WebApi.Tests.csproj`, `tests/Easy_Learn.UI.Tests/Easy_Learn.UI.Tests.csproj`; Modify `Easy_Learn.sln`, `Easy_learn.WebApi/Program.cs`

- [ ] Add `public partial class Program { }` at the end of `Easy_learn.WebApi/Program.cs` (required by `WebApplicationFactory`).
- [ ] Create the API test project with `xunit`, `Microsoft.AspNetCore.Mvc.Testing`, `FluentAssertions`, `Microsoft.NET.Test.Sdk`, referencing `Easy_learn.WebApi`.
- [ ] Create the UI test project (xUnit + `Moq` or `NSubstitute`) referencing `Easy_Learn.UI`.
- [ ] `dotnet sln Easy_Learn.sln add tests/*/*.csproj`
- [ ] Write `WebApiSmokeTests.AppStarts` using `WebApplicationFactory<Program>` and assert a 200/404 (not 500) on `/swagger/v1/swagger.json`.
- [ ] Run `dotnet test` → Expected: PASS, 1 test.
- [ ] Commit: `test: add xUnit test projects and API smoke test`

### Task 0.2: Add CI workflow
**Priority:** P0 · **Files:** Create `.github/workflows/ci.yml`

- [ ] Add a `ubuntu-latest` job with `actions/setup-dotnet@v4` (`10.0.x`), `dotnet restore`, `dotnet build -c Release`, `dotnet test -c Release --no-build`, `dotnet list package --vulnerable --include-transitive`.
- [ ] Push a branch and confirm the workflow is green → Expected: all steps pass.
- [ ] Commit: `ci: build, test and vulnerability scan`

### Task 0.3: Record the baseline
**Priority:** P1 · **Files:** Create `docs/architecture/baseline.md`

- [ ] Run `dotnet build Easy_Learn.sln -v q 2>&1 | tee /tmp/baseline.log`.
- [ ] Record: warning count by code (CS8618, CS0108, …), build time, test count.
- [ ] Commit: `docs: record pre-refactor build baseline`

### Task 0.4: Central package management
**Priority:** P2 · **Files:** Create `Directory.Packages.props`; Modify `Directory.Build.props`, every `.csproj`

- [ ] Move all `PackageReference` versions into `Directory.Packages.props` with `<ManagePackageVersionsCentrally>true</ManagePackageVersionsCentrally>`, keeping one version per package (reconcile `Microsoft.VisualStudio.Web.CodeGeneration.Design 10.0.2` vs the 10.0.14 family, and the `NuGet.* 7.9.0` pair).
- [ ] Drop packages with no usage (`NuGet.Packaging`, `NuGet.Protocol`, `System.Security.Cryptography.Pkcs` if unused) after `rg` confirms zero references.
- [ ] Run `dotnet restore && dotnet build` → Expected: PASS.
- [ ] Commit: `build: central package management and remove unused packages`

---

## Phase 1: Structure & Layering

**Exit criteria:** the target project graph of §2 exists, `WebApi` contains only transport code and the composition root, and the UI still builds against the generated client.

### Task 1.1: Extract `Easy_Learn.Domain`
**Priority:** P1 · **Files:** Create `Easy_Learn.Domain/Easy_Learn.Domain.csproj`; Move `Easy_Learn.Data/Entities/*` → `Easy_Learn.Domain/Entities/`

- [ ] Create the class library, `dotnet sln add`.
- [ ] `git mv Easy_Learn.Data/Entities Easy_Learn.Domain/Entities`, update namespaces to `Easy_Learn.Domain.Entities`.
- [ ] Update `using` directives solution-wide (compile errors are the checklist).
- [ ] `dotnet build` → Expected: PASS.
- [ ] Commit: `refactor: extract domain project with entities`

### Task 1.2: Introduce enums and replace free-form status strings
**Priority:** P1 · **Files:** Create `Easy_Learn.Domain/Enums/{CourseStatus,RequestStatus,OrderStatus,RoleNames}.cs`; Modify `CourseEntity.cs:20`, `RequestForTeacherEntity.cs:15`, `OrderEntity.cs`

- [ ] Define `CourseStatus { Draft, Pending, Approved, Rejected }`, `RequestStatus { Pending, Approved, Rejected }`, `OrderStatus`.
- [ ] Replace `string Status` / `bool IsSuccess` pairs with the enum; keep a temporary `IsSuccess` computed property during migration.
- [ ] Configure EF conversion in Phase 2 (`HasConversion<string>()` or int).
- [ ] Update DTOs/views that read the strings; update the AutoMapper profile.
- [ ] `dotnet test` → Expected: PASS.
- [ ] Commit: `refactor(domain): replace status strings with enums`

### Task 1.3: Extract `Easy_Learn.Application`
**Priority:** P1 · **Files:** Create `Easy_Learn.Application/`; Move `DTOs/`, `Validators/`, `Contracts/`, `Mapping Profile/`

- [ ] Create the project referencing `Domain` only (`dotnet sln add`).
- [ ] Move DTOs, validators, service/repository interfaces and the AutoMapper profile; update namespaces.
- [ ] `WebApi` gets `ProjectReference` to `Application`.
- [ ] `dotnet build` → Expected: PASS.
- [ ] Commit: `refactor: extract application project (dtos, validators, contracts)`

### Task 1.4: Extract `Easy_Learn.Infrastructure`
**Priority:** P2 · **Files:** Create `Easy_Learn.Infrastructure/`; Move `Easy_Learn.Data/Easy_LearnDbContext.cs`, `Services/Repositories/*`, `Migrations/*`, email/JWT helpers

- [ ] Prerequisite: Task 3.4 (services no longer inject `Easy_LearnDbContext` directly).
- [ ] Create the project referencing `Application` + `Domain`; add EF Core/Identity packages there, remove them from `WebApi`.
- [ ] `git mv` DbContext, repositories, `UnitOfWork`, migrations, `MessageSender`, JWT token factory.
- [ ] Remove `MigrationsAssembly("Easy_learn.WebApi")` (`Program.cs:28`); migrations now live beside the DbContext.
- [ ] `dotnet ef migrations list --project Easy_Learn.Infrastructure` → Expected: 3 migrations listed, snapshot matches.
- [ ] `dotnet build && dotnet test` → Expected: PASS.
- [ ] Commit: `refactor: extract infrastructure project (ef core, repos, migrations)`

### Task 1.5: Slim `Easy_learn.WebApi` to transport + composition root
**Priority:** P2 · **Files:** Modify `Easy_learn.WebApi/Program.cs`, `Controllers/*`

- [ ] Move the remaining business logic out of controllers (`TeacherController.cs:75-82`, `CommentController.cs:122-141`).
- [ ] Keep only controllers, middleware, filters, `Program.cs`, Swagger.
- [ ] `dotnet build` → Expected: PASS; folder tree shows no `Services/`, `DTOs/`, `Migrations/`.
- [ ] Commit: `refactor: slim webapi to transport layer`

### Task 1.6: Consolidate `global using` directives
**Priority:** P2 · **Files:** Modify `Program.cs:1`, `UnitOfWork.cs:1-2`, `CourseRepository.cs:1-2`, `UserService.cs:1-2`, `AutoMapperProfile.cs:1`

- [ ] Delete scattered `global using` lines; rely on `ImplicitUsings` + explicit usings, or add one `GlobalUsings.cs` per project.
- [ ] `dotnet build` → Expected: PASS.
- [ ] Commit: `refactor: centralize global usings`

### Task 1.7: UI contracts without drift
**Priority:** P1 · **Files:** Modify `easylearn.nswag`, `Easy_Learn.UI/Easy_Learn.UI.csproj`; Delete hand-edited partials in `Easy_Learn.UI/Services/Base/`

- [ ] Decide: (a) NSwag MSBuild generation from the running API, (b) Kiota, or (c) share a `Contracts` project. Recommended: (a) for minimal change.
- [ ] Set `internalsettings.runtime` to `Net100`/compatible, an explicit `output` path, and a `dotnet nswag` tool entry in `dotnet-tools.json`.
- [ ] Add an MSBuild target (or CI step) that regenerates `ServiceClient.cs` from `https://localhost:7297/swagger/v1/swagger.json`.
- [ ] Delete the hand-maintained partials; move UI-only helpers to `Easy_Learn.UI/Services/`.
- [ ] `dotnet build Easy_Learn.UI` → Expected: PASS.
- [ ] Commit: `build(ui): regenerate API client from OpenAPI instead of hand-editing`

---

## Phase 2: Data Model

**Exit criteria:** DbContext is thin, every string has a length, indexes cover the known predicates, deletion is defined, and the migration is reviewed.

### Task 2.1: Split `OnModelCreating` into configurations
**Priority:** P1 · **Files:** Create `Easy_Learn.Infrastructure/Persistence/Configurations/*.cs`; Modify `Easy_LearnDbContext.cs:35-120`

- [ ] One `IEntityTypeConfiguration<T>` per entity; move keys, indexes, foreign keys, lengths.
- [ ] `OnModelCreating` becomes `modelBuilder.ApplyConfigurationsFromAssembly(...)`.
- [ ] `dotnet ef migrations add SplitConfigurations` → Expected: empty/up-only migration (no schema change).
- [ ] Commit: `refactor(data): entity type configurations`

### Task 2.2: Move seed data out of `OnModelCreating`
**Priority:** P0 · **Files:** Create `Easy_Learn.Infrastructure/Persistence/EasyLearnSeeder.cs`; Modify `Easy_LearnDbContext.cs:55-117`

- [ ] Remove seeded users/roles/stamps and the hardcoded password hash (`:72-77`) from the model.
- [ ] Implement an idempotent `IDataSeeder` run at startup in Development only; passwords come from configuration/user-secrets.
- [ ] Add a startup guard that fails fast if the default seeded password is configured in Production.
- [ ] `dotnet ef migrations add MoveSeedOutOfModel` → review that only seed `data` operations are removed.
- [ ] Commit: `fix(data): remove seeded credentials from the model`

### Task 2.3: Column lengths and money type
**Priority:** P0 · **Files:** Modify every new configuration class; `CourseEntity.cs:15`, `OrderEntity.cs:16`, `AuditLogEntity.cs`

- [ ] Add `HasMaxLength` to every string (e.g. name 200, email 256, status 32, description 4000, URL 500, `AuditLog.Action` 100, `Details` 4000).
- [ ] Convert money (`int`) to `decimal(18,2)`; audit every conversion in services/views.
- [ ] `dotnet ef migrations add ColumnLengthsAndMoney`; review the generated `AlterColumn` list.
- [ ] `dotnet test` → Expected: PASS.
- [ ] Commit: `fix(data): bounded column lengths and decimal money`

### Task 2.4: Indexes for real query predicates
**Priority:** P0 · **Files:** configurations for `AuditLog`, `Course`, `Notification`, `CommentReaction`, `Order`

- [ ] `AuditLogs(DateTime)`, `Courses(CategoryId, IsSuccess/Status)`, `Courses(TeacherId, Status)`, `Notifications(UserId, CreatedAt)`, `Orders(UserId, CreatedAt)`.
- [ ] Unique index `CommentReactions(CommentId, UserId)` (dedupe existing rows first).
- [ ] `dotnet ef migrations add QueryIndexes`.
- [ ] Verify with `SET STATISTICS IO ON` on the admin dashboard queries → Expected: logical reads drop.
- [ ] Commit: `perf(data): add indexes for query predicates`

### Task 2.5: Deletion policy (cascade or soft delete)
**Priority:** P0 · **Files:** Modify `Easy_LearnDbContext.cs:38-41`, configurations; Create `SoftDeletableEntity`/query filter

- [ ] Decide per aggregate: cascade for owned children (order details, comment replies/reactions), `Restrict` for content that must not disappear silently, soft delete for users/courses/comments.
- [ ] Add `IsDeleted` + `DeletedAt` and a global query filter for soft-deleted aggregates.
- [ ] `dotnet ef migrations add DeletionPolicy`.
- [ ] Add a test that deletes a course with comments/order details and asserts no orphans.
- [ ] Commit: `fix(data): explicit cascade and soft-delete policy`

### Task 2.6: Concurrency tokens
**Priority:** P1 · **Files:** configurations of mutable aggregates (`Order`, `Course`, `User`)

- [ ] Add `HasRowVersion`/`IsRowVersion` on the aggregates that admin + teacher can edit simultaneously.
- [ ] Map `DbUpdateConcurrencyException` to a 409 in the API (Task 3.8).
- [ ] Add a concurrent-update test.
- [ ] Commit: `feat(data): optimistic concurrency on mutable aggregates`

### Task 2.7: Fix nullable annotations on entities
**Priority:** P1 · **Files:** all `Easy_Learn.Domain/Entities/*`

- [ ] Annotate reference navs as required (`= null!` with a comment) or optional (`?`).
- [ ] Use `required` for non-null scalars where appropriate.
- [ ] `dotnet build` → Expected: CS8618 warnings drop to 0 in the Domain project.
- [ ] Commit: `fix(domain): correct nullable annotations`

### Task 2.8: Rename misspelled members
**Priority:** P2 · **Files:** entities + DTOs + views; migration

- [ ] Rename `ModifilyTime→ModifiedAt`, `Descrption→Description`, `Finaly→FinalPrice`, `Total_Price→TotalPrice`, `Address_Video→VideoAddress`, `Title_Video→VideoTitle`, `Level_Course→CourseLevel`, `Super_Description*→ShortDescription/LongDescription`.
- [ ] `dotnet ef migrations add RenameColumns`.
- [ ] Commit: `refactor(data): fix column and property naming`

### Task 2.9: Resolve the shadowed `Users` DbSet
**Priority:** P2 · **Files:** Modify `Easy_LearnDbContext.cs:15`

- [ ] Remove the `DbSet<UserEntity> Users` that shadows `IdentityDbContext.Users` (CS0108) and update callers to use the inherited property or `Set<UserEntity>()`.
- [ ] `dotnet build` → Expected: no CS0108.
- [ ] Commit: `refactor(data): remove shadowed Users DbSet`

---

## Phase 3: Web API

**Exit criteria:** correct middleware order, policy-based authorization, repositories are the only write path, no duplicate validation, consistent ProblemDetails, cancellation everywhere.

### Task 3.1: Fix the middleware pipeline order
**Priority:** P0 · **Files:** Modify `Easy_learn.WebApi/Program.cs:137-143`

- [ ] Order: exception handler → HSTS → HTTPS redirection → CORS → rate limiter → authentication → authorization → Serilog request logging → endpoints.
- [ ] Add `app.UseExceptionHandler()` with a ProblemDetails writer.
- [ ] Add an integration test asserting a thrown exception returns a 500 ProblemDetails JSON body.
- [ ] Commit: `fix(api): correct middleware pipeline order`

### Task 3.2: Policy-based authorization
**Priority:** P0 · **Files:** Create `Easy_Learn.Application/Authorization/{Policies,Requirements}/*`; Modify `Program.cs`, `Controllers/*`

- [ ] Register `AddAuthorization` with policies: `AdminOnly`, `TeacherOrAdmin`, `AuthenticatedUser`, `CommentModerator`, `ResourceOwner`.
- [ ] Replace all 51 `[Authorize(Roles = "...")]` attributes with policies.
- [ ] Add ownership checks in `CommentController.Verify`, `AnswerQuestionController.Update/Delete` (via a `ResourceOwner` handler or explicit service check).
- [ ] Add integration tests: a normal user gets 403 on admin endpoints and on another user's resources.
- [ ] Commit: `feat(api): policy-based authorization with ownership checks`

### Task 3.3: EF Core global options
**Priority:** P1 · **Files:** Modify `Program.cs:26-29`

- [ ] `AddDbContextPool<Easy_LearnDbContext>(o => o.UseSqlServer(cs, sql => { sql.MigrationsAssembly(...); sql.EnableRetryOnFailure(); }).UseQuerySplittingBehavior(QuerySplittingBehavior.SplitQuery))`.
- [ ] Add `AsNoTracking` on read-only queries (or `AsNoTrackingWithIdentityResolution` where graphs are needed).
- [ ] Commit: `perf(api): split queries, retry policy and no-tracking reads`

### Task 3.4: Fix UnitOfWork and the write path
**Priority:** P0 · **Files:** Modify `Program.cs:64`, `Services/Repositories/GenericRepository.cs:15,34,43`, `Contracts/IUnitOfWork.cs`, `Services/UnitOfWork.cs:51-54`

- [ ] Register `IUnitOfWork` as `Scoped` (not `Transient`).
- [ ] Remove `SaveChangesAsync` from every repository method; `UnitOfWork.SaveChangesAsync` is the only commit.
- [ ] Remove `Dispose()` of the DI-owned DbContext from `UnitOfWork`.
- [ ] Update service call sites to call `await _unitOfWork.SaveChangesAsync()` once per use case.
- [ ] Add a test proving one SaveChanges per operation (e.g. EF command counter).
- [ ] Commit: `fix(api): make UnitOfWork the single transaction boundary`

### Task 3.5: Stop services from injecting the DbContext directly
**Priority:** P1 · **Files:** Modify `AdminCourseService.cs:14`, `AdminDashboardService.cs`, `AdminOrderService.cs`, `AdminQuestionService.cs`, `TeacherDashboardService.cs:14`, `UserManagementService.cs:16`, `NotificationService.cs:10`, `AuditService.cs:28`

- [ ] Install `dotnet build` analyzer or use `rg 'Easy_LearnDbContext' Services/` as the checklist.
- [ ] For each service either use the repository/UoW or introduce a focused query interface in `Application` implemented in `Infrastructure`.
- [ ] `rg -c 'Easy_LearnDbContext' Easy_learn.WebApi/Services` → Expected: 0.
- [ ] `dotnet test`.
- [ ] Commit: `refactor(api): remove direct DbContext usage from services`

### Task 3.6: Remove duplicate validation
**Priority:** P1 · **Files:** Modify `CourseService.cs:21,133`, `CommentService.cs:22,94`, `CategoryService.cs:23,68`, `VideoService.cs:20,72`, `QuestionCourseService.cs:22,89`, `AnswerQuestionService.cs:21,79`, `TeacherService.cs:32`

- [ ] Delete every `new XValidator().Validate(...)` inside services; the global `ValidationFilter` already runs validators through DI.
- [ ] Confirm each validator is registered by the assembly scan (`Program.cs:24`).
- [ ] Add a test that an invalid DTO yields 422/400 exactly once.
- [ ] Commit: `refactor(api): single validation path`

### Task 3.7: Real HTTP semantics
**Priority:** P0 · **Files:** Modify `Controllers/*` (e.g. `AuthenticationController.cs:20-28`, `CourseController.cs:68`, `VideoController.cs:32`)

- [ ] Map `Response` to `Results`: success → 200/201/204; validation → 422; auth failure → 401; forbidden → 403; not found → 404; conflict → 409; unexpected → 500.
- [ ] Introduce `ApiResult<T>`/`ToActionResult(this Response<T>)` in `Services/Base`.
- [ ] Add `[ProducesResponseType]` metadata for Swagger.
- [ ] Add tests per status mapping.
- [ ] Commit: `fix(api): map service results to correct HTTP status codes`

### Task 3.8: Global exception handling with ProblemDetails
**Priority:** P1 · **Files:** Modify `Middleware/AuditExceptionMiddleware.cs:87-88`

- [ ] Convert it to an `IExceptionHandler` writing `ProblemDetails` (not a hand-built JSON string) with a trace id.
- [ ] Keep the audit-log side effect, but persist it on a background queue so a DB failure cannot mask the original error.
- [ ] Test: forced exception → 500 application/problem+json, audit row written.
- [ ] Commit: `refactor(api): problemdetails exception handler`

### Task 3.9: CancellationToken end-to-end
**Priority:** P1 · **Files:** all controllers, services, repositories

- [ ] Add `CancellationToken cancellationToken` to controller actions (`HttpContext.RequestAborted`), service and repository interfaces and implementations; pass through EF calls.
- [ ] Add an analyzer rule (`ASP0009`-style) or `rg` check to prevent regressions.
- [ ] Commit: `refactor(api): propagate CancellationToken`

### Task 3.10: Consistent time source
**Priority:** P2 · **Files:** Modify 17 `DateTime.Now` call sites in services

- [ ] Register `TimeProvider.System` and inject `TimeProvider`; replace all `DateTime.Now` with `_time.GetUtcNow()`.
- [ ] `rg 'DateTime\.Now' Easy_learn.WebApi` → Expected: 0.
- [ ] Commit: `refactor(api): use TimeProvider and UTC`

### Task 3.11: Decompose god services
**Priority:** P2 · **Files:** Modify `UserManagementService.cs` (364), `CommentService.cs` (311), `TeacherDashboardService.cs` (276)

- [ ] Split by responsibility (e.g. `UserQueryService` / `UserCommandService`; `CommentQueryService` / `CommentModerationService`; dashboard queries into a read model).
- [ ] Keep public interfaces stable during the split.
- [ ] `dotnet test` → Expected: PASS.
- [ ] Commit: `refactor(api): split oversized services`

### Task 3.12: Mapping consistency
**Priority:** P2 · **Files:** Modify `AutoMapperProfile.cs`, `CourseRepository.cs:25-46,52-73`, `CourseService.cs:144-154`, `AuditController.cs:23,37`

- [ ] Never return entities from controllers (e.g. `AuditLogEntity`).
- [ ] Choose AutoMapper `ProjectTo` for read queries, or delete AutoMapper and standardize on manual projections; do not do both.
- [ ] Add `AssertConfigurationIsValid()` in a test.
- [ ] Commit: `refactor(api): one mapping strategy`

---

## Phase 4: UI (BFF)

**Exit criteria:** one place attaches the token, no sync-over-async, no TLS bypass, no dead assets, consistent error handling.

### Task 4.1: Bearer DelegatingHandler
**Priority:** P0 · **Files:** Create `Easy_Learn.UI/Services/Auth/BearerTokenHandler.cs`; Modify `Program.cs`, 17 controller files, 3 hubs

- [ ] Handler reads the JWT claim from the cookie principal and sets `Authorization` on the outgoing request.
- [ ] Register `AddHttpClient<IClient, Client>().AddHttpMessageHandler<BearerTokenHandler>()`.
- [ ] Delete the 80 duplicated `DefaultRequestHeaders.Authorization = ...` lines.
- [ ] `rg 'DefaultRequestHeaders.Authorization' Easy_Learn.UI` → Expected: only in the handler.
- [ ] Commit: `refactor(ui): attach bearer token via DelegatingHandler`

### Task 4.2: Remove raw HttpClient and TLS bypass
**Priority:** P0 · **Files:** Modify `Services/UiErrorReporter.cs:29-31,66`, `Middleware/UiErrorReportingMiddleware.cs:14-17,49`

- [ ] Inject `IHttpClientFactory`; delete `DangerousAcceptAnyServerCertificateValidator`.
- [ ] Replace fire-and-forget `Task.Run` with a `Channel<string>` + `BackgroundService` consumer.
- [ ] `rg 'DangerousAcceptAnyServerCertificateValidator|new HttpClient' Easy_Learn.UI` → Expected: 0.
- [ ] Commit: `fix(ui): remove TLS bypass and fire-and-forget error reporting`

### Task 4.3: Remove sync-over-async
**Priority:** P0 · **Files:** Modify `Controllers/CourseController.cs:35,40`

- [ ] After `Task.WhenAll`, `await` the tasks instead of `coursesTask.Result` / `categoriesTask.Result`.
- [ ] `rg '\.Result\b|\.Wait\(\)|GetAwaiter\(\)\.GetResult' Easy_Learn.UI` → Expected: 0.
- [ ] Commit: `fix(ui): remove sync-over-async`

### Task 4.4: CancellationToken from `RequestAborted`
**Priority:** P1 · **Files:** all UI controllers/hubs

- [ ] Pass `HttpContext.RequestAborted` into every `_client.*Async(..., cancellationToken)` call.
- [ ] `rg -c 'await _client\.'` vs `rg -c 'RequestAborted'` → Expected: counts align.
- [ ] Commit: `refactor(ui): propagate request cancellation`

### Task 4.5: Cookie and claim hygiene
**Priority:** P0 · **Files:** Modify `Program.cs:17-28`, `Controllers/AuthenticationController.cs:63-73`

- [ ] Do not store the raw JWT in `ClaimTypes.NameIdentifier`; store minimal claims (sub, name, role, exp) and keep the token server-side or in an encrypted, `HttpOnly` cookie.
- [ ] Set `Cookie.SecurePolicy = Always`, `SameSite = Lax` (drop the global `SameSiteMode.None`), and a short `ExpireTimeSpan` with sliding renewal.
- [ ] Add a test that the cookie does not contain the raw token.
- [ ] Commit: `fix(ui): minimal claims and hardened auth cookie`

### Task 4.6: Authenticate SignalR hubs
**Priority:** P0 · **Files:** Modify `Hubs/CommentHub.cs:12`, `Hubs/AnswersHub.cs`, `Hubs/CartHub.cs`, `Program.cs`

- [ ] Add `[Authorize]` to every hub and read identity from `Context.User` / `Context.GetHttpContext()`.
- [ ] Remove `string token` parameters from hub methods and the JS callers.
- [ ] Never mutate a shared client's `DefaultRequestHeaders` per invocation; resolve a scoped client per call.
- [ ] Add an integration test: anonymous hub call is rejected.
- [ ] Commit: `fix(ui): authorize hubs and remove client-supplied tokens`

### Task 4.7: Truly async email
**Priority:** P1 · **Files:** Modify `Services/MessageSender.cs:17-40`

- [ ] Replace obsolete `SmtpClient` with `MailKit` (async) or run the send on a background queue with `SmtpClient` isolated to a worker.
- [ ] `SendEmailAsync` must contain an `await` on the send.
- [ ] Commit: `fix(ui): async email sending`

### Task 4.8: Consistent UI error handling
**Priority:** P1 · **Files:** Modify `Controllers/HomeController.cs` (`Details`, `QuestionsCourse`), `Areas/Admin/Controllers/ManageController.cs`

- [ ] Wrap every action that calls the API in try/catch → `_errorReporter.Report` → error view (same pattern as `TeacherController`).
- [ ] Or implement a global action filter that centralizes it; do not mix both.
- [ ] Commit: `fix(ui): consistent api error handling`

### Task 4.9: Consolidate layouts and partials
**Priority:** P2 · **Files:** `Views/Shared/_Layout*.cshtml`, `Areas/Admin/Views/Shared/_Layout.cshtml`, `_CommentPartial.cshtml` (both copies), `Views/Teacher/Create.cshtml` vs `EditCourse.cshtml`

- [ ] Merge the three user/teacher layouts into one with sections/partials; keep the Admin layout separate.
- [ ] Merge the two `_CommentPartial` versions into one parameterized partial.
- [ ] Extract the shared JS/CSS of Create/EditCourse into a shared partial.
- [ ] Visual smoke test of the affected pages.
- [ ] Commit: `refactor(ui): consolidate layouts and partials`

### Task 4.10: Asset cleanup and one CDN strategy
**Priority:** P2 · **Files:** `Easy_Learn.UI.csproj:10-14,30-40`, `wwwroot/js/Answer.js`, `wwwroot/build/ckeditor.js`, `wwwroot/css/{cover,covernew,style,global}.css`, `_Layout*.cshtml`

- [ ] Delete dead assets (`Answer.js` is loaded by no view; `build/ckeditor.js` unused because views use the CDN).
- [ ] Choose CDN **or** local for Bootstrap/CKEditor and apply it everywhere (currently 5.1.3 CDN vs 5.3.2 local).
- [ ] Remove the empty `Folder Include` entries (`Areas\Admin\Data`, `Areas\Admin\Models`, duplicate `wwwroot\Videos`).
- [ ] Verify pages render; commit: `chore(ui): remove dead assets and unify vendor strategy`

### Task 4.11: Move inline JS/CSS out of views
**Priority:** P2 · **Files:** 826 lines of inline JS across ~90 `<script>` tags

- [ ] Move page scripts to `wwwroot/js/pages/<page>.js` with a `@section Scripts` block.
- [ ] Keep Razor-generated config in a small inline `<script type="application/json">` bootstrap element.
- [ ] Commit per page group: `refactor(ui): extract inline scripts`

### Task 4.12: Replace ViewBag pagination with a typed model
**Priority:** P2 · **Files:** `Controllers/TeacherController.cs:164-178`, 230 ViewBag usages in views

- [ ] Introduce `PagedViewModel<T>` (`Items`, `Page`, `PageSize`, `TotalPages`, `HasNext`, `HasPrevious`).
- [ ] Migrate the pagination paths first; leave unrelated ViewBag usage alone.
- [ ] Commit: `refactor(ui): typed pagination view model`

---

## Phase 5: Performance

**Exit criteria:** every hotspot below has a before/after measurement, and the list endpoints are bounded.

### Task 5.1: `UserService.GetProfile` in-memory paging
**Priority:** P1 · **Files:** Modify `UserService.cs:101-120`

- [ ] Replace the four full-collection loads + `TakeLast(3)`/`Count()` with projected, ordered, limited queries (`.Select(...).Take(3)`, `.CountAsync()` in SQL).
- [ ] Commit: `perf(api): push profile paging into SQL`

### Task 5.2: Batch prerequisite inserts
**Priority:** P1 · **Files:** Modify `CourseService.cs:44-51,160-167`

- [ ] Collect entities and `AddRange` + a single `SaveChangesAsync` (after Task 3.4).
- [ ] Commit: `perf(api): batch prerequisite inserts`

### Task 5.3: Batch order purchase
**Priority:** P1 · **Files:** Modify `OrderService.Buy`

- [ ] Replace the per-course `_courseService.Buy` loop with one transaction: validate all, `AddRange` order details, a single save; roll back on any failure.
- [ ] Add a test for a partially invalid order (nothing is persisted).
- [ ] Commit: `perf(api): transactional batch order purchase`

### Task 5.4: Teacher dashboard query count
**Priority:** P2 · **Files:** Modify `TeacherDashboardService.cs:43-58`

- [ ] Collapse ~9 sequential queries into 2–3 aggregated queries (grouped counts/sums) or a single projection with subqueries.
- [ ] Measure with EF logging: query count before/after.
- [ ] Commit: `perf(api): consolidate teacher dashboard queries`

### Task 5.5: Notification broadcast
**Priority:** P1 · **Files:** Modify `NotificationService.cs:37-51`

- [ ] Use `ExecuteUpdateAsync`/`INSERT ... SELECT` or batched inserts in chunks instead of loading every user id.
- [ ] Measure memory and time for 10k users.
- [ ] Commit: `perf(api): set-based notification broadcast`

### Task 5.6: Pagination on unbounded lists
**Priority:** P1 · **Files:** Modify `CourseRepository.cs:77-152`, `CommentRepository.cs:35`, `QuestionCourseRepository.cs:34`, `OrderRepository.cs:78`

- [ ] Add `page`/`pageSize` (cap 100) and return `PagedDto<T>` consistent with the existing admin endpoints.
- [ ] Update UI callers to the paged overload.
- [ ] Commit: `perf(api): paginate list endpoints`

### Task 5.7: Existence checks and current-user caching
**Priority:** P2 · **Files:** Modify `UserRepository.cs:37`; services using `FindByNameAsync`

- [ ] `IsStudent` uses `AnyAsync`.
- [ ] Resolve the current user once per request (a scoped `ICurrentUser` service) instead of repeated `_userManager.FindByNameAsync`.
- [ ] Commit: `perf(api): AnyAsync and per-request current user`

### Task 5.8: Caching for reference data
**Priority:** P2 · **Files:** `CategoryService`, `AdminDashboardService`, UI reference lookups

- [ ] Add `IMemoryCache` for categories/roles (short TTL + invalidation on write); keep `NotificationBadgeService` as the pattern.
- [ ] Do not cache user-specific data.
- [ ] Measure the dashboard endpoints.
- [ ] Commit: `perf: cache reference data`

### Task 5.9: UI parallel calls
**Priority:** P2 · **Files:** `Areas/Admin/Controllers/HomeController.cs:34-48`, `Controllers/TeacherController.CreateCourse`

- [ ] Run independent HTTP calls concurrently (`Task.WhenAll`) and reuse results instead of calling `GetAsync` then `POST`.
- [ ] Commit: `perf(ui): parallelize independent api calls`

---

## Phase 6: Security & Configuration

**Exit criteria:** no secret in git history is still valid, CORS is restricted, TLS validation is on, auth endpoints are rate-limited.

### Task 6.1: Remove secrets and rotate them
**Priority:** P0 · **Files:** Modify `appsettings.json`, `appsettings.Development.json`

- [ ] Move SQL password, JWT key, SMTP credentials to `dotnet user-secrets` in development and environment variables/secret store in production.
- [ ] Rotate every exposed credential (SMTP password, DB password, JWT key invalidates all tokens).
- [ ] Add a startup validation that fails fast if a required secret is missing.
- [ ] Add `appsettings.json.example` with placeholders.
- [ ] Commit: `fix(security): remove committed secrets and validate configuration`

### Task 6.2: Restrict CORS
**Priority:** P0 · **Files:** Modify `Program.cs:119-126`

- [ ] Replace `AllowAnyOrigin/AnyMethod/AnyHeader` with configured origins (`Cors:AllowedOrigins`) and limited headers/methods.
- [ ] Commit: `fix(security): restrict CORS`

### Task 6.3: JWT hardening
**Priority:** P1 · **Files:** Modify `Program.cs:101-118`, `UserService.cs:165`

- [ ] Validate issuer/audience/lifetime, require a signing key of minimum length, reduce the 30-day lifetime to 15–60 minutes with a refresh token.
- [ ] Add refresh-token rotation and revocation (store hashes).
- [ ] Commit: `feat(security): short-lived access tokens with refresh`

### Task 6.4: Rate limiting on auth and write endpoints
**Priority:** P1 · **Files:** Modify `Program.cs`

- [ ] `AddRateLimiter` with a fixed window for `/api/Authentication/*` and a token bucket for the rest; `UseRateLimiter`.
- [ ] Test: the 6th login attempt in a minute is 429.
- [ ] Commit: `feat(security): rate limiting`

### Task 6.5: Secure file uploads
**Priority**: P1 · **Files:** Modify `Easy_Learn.UI/Controllers/TeacherController.cs` (`CreateCourse` file save)

- [ ] Validate extension allowlist, content type and size; generate a server-side file name; resolve the path with `Path.GetFullPath` and verify it stays under `wwwroot/Images/course`.
- [ ] Add a test for a `../` file name.
- [ ] Commit: `fix(security): validate course image uploads`

### Task 6.6: Security headers
**Priority:** P2 · **Files:** Modify both `Program.cs`

- [ ] Add HSTS, `X-Content-Type-Options`, `Referrer-Policy`, `X-Frame-Options`/CSP frame-ancestors, and a starter CSP for the UI.
- [ ] Commit: `feat(security): security headers`

### Task 6.7: Identity hardening
**Priority:** P2 · **Files:** Modify `Program.cs:30-53`

- [ ] Review lockout, password policy, email confirmation, and remove the duplicate cookie schemes left by `AddIdentity` when JWT is the default.

- [ ] Commit: `feat(security): identity policy review`

---

## Phase 7: Quality Gates

**Exit criteria:** analyzers enforce the layering, critical paths are tested, and CI blocks regressions.

### Task 7.1: Analyzers and `.editorconfig`
**Priority:** P1 · **Files:** Create `.editorconfig`; Modify `Directory.Build.props`

- [ ] Enable `EnableNETAnalyzers`, `AnalysisLevel=latest`, `TreatWarningsAsErrors` (incrementally), and EF analyzers.
- [ ] Add `Microsoft.CodeAnalysis.NetAnalyzers`/`Roslynator` if desired.
- [ ] Fix the remaining warnings project by project.
- [ ] Commit: `build: enable analyzers`

### Task 7.2: Critical-path tests
**Priority:** P1 · **Files:** `tests/Easy_Learn.WebApi.Tests/*`

- [ ] Integration tests (WebApplicationFactory + a SQL Server container): login, register, course purchase, comment moderation, admin role checks, ownership denial.
- [ ] Assert `AssertConfigurationIsValid()` for AutoMapper.
- [ ] Commit: `test: critical API paths`

### Task 7.3: Layering tests
**Priority:** P2 · **Files:** `tests/Easy_Learn.Domain.Tests/ArchitectureTests.cs`

- [ ] Add `NetArchTest.Rules` asserting `Domain` depends on nothing, `Application` does not reference EF Core, `UI` does not reference backend projects.
- [ ] Commit: `test: enforce architecture rules`

### Task 7.4: CI hardening
**Priority:** P1 · **Files:** Modify `.github/workflows/ci.yml`

- [ ] Add `dotnet format --verify-no-changes`, the vulnerability scan, and a coverage threshold gate for the new test projects.
- [ ] Commit: `ci: format, vulnerability and coverage gates`

---

## 4. Self-Review Against the Audit

- **Data findings covered:** configurations (2.1), seeding (2.2), lengths/money (2.3), indexes (2.4), deletion (2.5), concurrency (2.6), nullability (2.7), naming (2.8), shadowed DbSet (2.9).
- **WebApi findings covered:** pipeline (3.1), authorization holes (3.2), EF options (3.3), UoW lifetime/dispose/save-per-repo (3.4), DbContext in services (3.5), double validation (3.6), HTTP semantics (3.7), exception middleware (3.8), cancellation (3.9), `DateTime.Now` (3.10), god services (3.11), mapping duplication (3.12), CORS/rate-limit/JWT in Phase 6.
- **UI findings covered:** header duplication (4.1), raw HttpClient/TLS/fire-and-forget (4.2), `.Result` (4.3), cancellation (4.4), cookie/claims (4.5), hubs (4.6), SmtpClient (4.7), error handling (4.8), layouts/partials (4.9), dead assets/CDN (4.10), inline JS (4.11), ViewBag (4.12), NSwag drift (1.7).
- **Performance findings covered:** 5.1–5.9 map one-to-one to the audit's §7 list.
- **Uncovered deliberately:** the optional full Domain/Infrastructure split is P2 (Task 1.4–1.5); `CourseEntity` decomposition is left out until the domain has behavior to justify it (YAGNI).
