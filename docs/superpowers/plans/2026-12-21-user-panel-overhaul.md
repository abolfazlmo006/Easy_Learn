# User Panel Overhaul ("Editorial Learning Studio") Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Fix all functional, security, performance, and UX bugs across the EasyLearn user dashboard and redesign it into a unified, full-stack "Editorial Learning Studio" with real profile/avatar management, read-tracked notifications, batch favorites, Jalali dates, a `Ctrl+K` command palette, and an asymmetric Bento dashboard home.

**Architecture:** Extend `UserEntity` (`Avatar`) and `NotificationEntity` (`IsRead`) with one EF Core migration, expose minimal REST endpoints on `UserController`, `NotificationController`, and `FavoriteController`, and consume them from `Easy_Learn.UI` via a partial `Client` class (`UserPanelMethods.cs`) without touching NSwag's generated `ServiceClient.cs`. Unify all user-panel routes (including Cart and Order History) under `_LayoutUser.cshtml`, convert all destructive GET endpoints to CSRF-protected POST actions, and modernize every view with Jalali formatting and scoped CSS/JS modules.

**Tech Stack:** .NET / ASP.NET Core MVC & WebApi, Entity Framework Core, xUnit, AutoMapper, Bootstrap 5.3 RTL, FontAwesome 6.4, SweetAlert2, vanilla ES5/ES6 modules.

**Spec:** [2026-12-21-user-panel-overhaul-design.md](file:///home/abolfazl/Easy_Learn/docs/superpowers/specs/2026-12-21-user-panel-overhaul-design.md)

## Global Constraints

- Target .NET SDK/TFM already configured in `Directory.Build.props`; add zero new NuGet packages (use built-in `System.Globalization.PersianCalendar` for Jalali dates).
- Never hand-edit `Easy_Learn.UI/Services/Base/ServiceClient.cs`; add all new UI API methods in `Easy_Learn.UI/Services/Base/UserPanelMethods.cs` as `partial interface IClient` / `partial class Client`.
- Store avatars under `wwwroot/Images/avatars/` via `FileUploadService.SaveAvatarAsync` (jpg/jpeg/png/webp, magic-byte check, max 5 MB, delete previous avatar on replacement).
- Convert every destructive action (`Questions/Delete`, `Favorite/Remove`, `Cart/Delete`) to `[HttpPost]` + `[ValidateAntiForgeryToken]`.
- Keep `/Notifications` as primary route and redirect `/Noifications` to `/Notifications` for backward compatibility.
- Scope all new CSS under `.ud-shell` in `Easy_Learn.UI/wwwroot/CSS/user-dashboard.css` with dark-mode parity in `Easy_Learn.UI/wwwroot/CSS/dark-mode.css`; remove dead `.uds-hero*` / `.uds-stats*` / `.uds-panel*` / `.uds-quick-*` rules.

## Review Focus

- **Cross-user notification IDOR**: Calling `PUT api/Notification/{id}/Read` or `DELETE api/Notification/{id}` with another user's notification ID must return `404 NotFound` and leave the row untouched (pinned by test in Task 3).
- **Avatar upload path traversal / spoofed extension**: Uploading a `.jpg` with non-JPEG magic bytes or a filename containing `..` to `UserController.UploadAvatar` must fail cleanly without writing to disk or updating `UserEntity.Avatar` (pinned by test in Task 4 & Task 8).
- **Empty or mismatched `ChangePassword` submission**: Submitting empty fields or mismatched `NewPassword` / `ConfirmNewPassword` must return the view with validation errors without calling `_client.ChangePasswordAsync` (pinned by test in Task 5).
- **Null/empty collections on `User/Questions` and `User/Index`**: A brand-new user with `null` or empty `courses`, `questions`, `answers`, `comments`, or `notifications` must render empty states without throwing `NullReferenceException` (pinned by tests in Task 7 & Task 9).
- **Legacy `/Noifications` bookmark**: Navigating to `/Noifications` must redirect to `/Notifications` instead of returning 404 (pinned by test in Task 10).

---

### Task 1: Domain Entities & EF Core Migration (`Avatar` & `IsRead`)

**Files:**
- Modify: `Easy_Learn.Domain/Entities/UserEntity.cs`
- Modify: `Easy_Learn.Domain/Entities/NotificationEntity.cs`
- Modify: `Easy_Learn.Infrastructure/Configurations/` (User & Notification entity configurations, if present)
- Create: `Easy_Learn.Infrastructure/Migrations/<timestamp>_AddUserAvatarAndNotificationReadState.cs`
- Test: `tests/Easy_Learn.WebApi.Tests/UserPanelSchemaTests.cs`

**Interfaces:**
- Produces:
  - `UserEntity.Avatar` (`string?`, max length 260)
  - `NotificationEntity.IsRead` (`bool`, default `false`)

- [ ] **Step 1: Write the failing test**

```csharp
// tests/Easy_Learn.WebApi.Tests/UserPanelSchemaTests.cs
public class UserPanelSchemaTests
{
    [Fact]
    public void UserEntity_HasNullableAvatar_And_NotificationEntity_DefaultsIsReadFalse()
    {
        var user = new UserEntity { Full_Name = "تست", UserName = "u1", Email = "u1@test.local" };
        var notification = new NotificationEntity { Title = "T", Message = "M", UserId = "u1" };

        Assert.Null(user.Avatar);
        Assert.False(notification.IsRead);
    }
}
```

- [ ] **Step 2: Run test to verify it fails**

Run: `dotnet test tests/Easy_Learn.WebApi.Tests --filter UserPanelSchemaTests`
Expected: FAIL with compile errors (`'UserEntity' does not contain a definition for 'Avatar'` and `'NotificationEntity' does not contain a definition for 'IsRead'`).

- [ ] **Step 3: Add `Avatar` to `UserEntity`, `IsRead` to `NotificationEntity`, configure max length 260 on `Avatar`, and generate EF Core migration**

Add `public string? Avatar { get; set; }` to `Easy_Learn.Domain/Entities/UserEntity.cs` and `public bool IsRead { get; set; }` to `Easy_Learn.Domain/Entities/NotificationEntity.cs`. Configure `Avatar` max length 260 and `IsRead` default `false` in the EF model configuration, then run `dotnet ef migrations add AddUserAvatarAndNotificationReadState --project Easy_Learn.Infrastructure --startup-project Easy_learn.WebApi`.

- [ ] **Step 4: Run tests to verify they pass**

Run: `dotnet test tests/Easy_Learn.WebApi.Tests --filter UserPanelSchemaTests`
Expected: PASS (1 passed).

- [ ] **Step 5: Commit**

```bash
git add Easy_Learn.Domain/Entities/UserEntity.cs Easy_Learn.Domain/Entities/NotificationEntity.cs Easy_Learn.Infrastructure/ tests/Easy_Learn.WebApi.Tests/UserPanelSchemaTests.cs
git commit -m "feat(domain): add UserEntity.Avatar and NotificationEntity.IsRead migration"
```

---

### Task 2: Backend Profile Update Endpoint & Enriched `ProfileUserDto` / `GetAnswerQuestionListDto`

**Files:**
- Create: `Easy_Learn.Application/DTOs/UserDto/UpdateProfileDto.cs`
- Modify: `Easy_Learn.Application/DTOs/UserDto/ProfileUserDto.cs`
- Modify: `Easy_Learn.Application/DTOs/AnswerQuestionDto/GetAnswerQuestionListDto.cs`
- Modify: `Easy_Learn.Application/Contracts/Services/IUserService.cs`
- Modify: `Easy_Learn.Application/Services/UserService.cs`
- Modify: `Easy_Learn.Infrastructure/Repositories/AnswerQuestionRepository.cs` (populate `QuestionCourseId`)
- Modify: `Easy_learn.WebApi/Controllers/UserController.cs`
- Test: `tests/Easy_Learn.WebApi.Tests/UserProfileApiTests.cs`

**Interfaces:**
- Consumes: `UserEntity.Avatar`, `NotificationEntity.IsRead` (Task 1)
- Produces:
  - `UpdateProfileDto` (`string Full_Name`, `int Age`, `string? Avatar`)
  - `ProfileUserDto` extended with `string Full_Name`, `int Age`, `string? Avatar`, `int UnreadNotificationCount`, `List<GetNotificationDto>? RecentNotifications`
  - `GetAnswerQuestionListDto.QuestionCourseId` (`int`)
  - `Task<Response> IUserService.UpdateProfile(UpdateProfileDto dto, string userName, CancellationToken cancellationToken = default)`
  - `PUT api/User/Profile` (`[Authorize(Policy = PolicyNames.AuthenticatedUser)]`)

- [ ] **Step 1: Write the failing API integration tests**

```csharp
// tests/Easy_Learn.WebApi.Tests/UserProfileApiTests.cs
// Using EasyLearnApiFactory:
// 1. UpdateProfile_UpdatesFullNameAgeAndAvatar_AndReturnsUpdatedValuesInGetProfile
//    - PUT /api/User/Profile with { Full_Name = "علی رضایی", Age = 27, Avatar = "abc123.webp" } -> 200 OK, SuccessFul == true
//    - GET /api/User/Profile -> Full_Name == "علی رضایی", Age == 27, Avatar == "abc123.webp"
// 2. UpdateProfile_RejectsBlankFullName_With422
//    - PUT /api/User/Profile with { Full_Name = "   ", Age = 25 } -> 422 UnprocessableEntity
// 3. GetProfile_IncludesQuestionCourseIdOnAnswers_AndUnreadNotificationCount
//    - Assert answers[0].QuestionCourseId > 0 and UnreadNotificationCount == expected
```

- [ ] **Step 2: Run tests to verify they fail**

Run: `dotnet test tests/Easy_Learn.WebApi.Tests --filter UserProfileApiTests`
Expected: FAIL (compile error / 404 on `PUT /api/User/Profile`).

- [ ] **Step 3: Implement DTOs, repository projection, `UserService.UpdateProfile` / `GetProfile`, and `UserController.UpdateProfile`**

- In `UpdateProfileDto`: validate `Full_Name` (required, 2..100 chars) and `Age` (5..120), optional `Avatar` (max 260, plain filename only — reject `/` or `\`).
- In `AnswerQuestionRepository`: project `QuestionCourseId = a.QuestionCourseId` into `GetAnswerQuestionListDto`.
- In `UserService.GetProfile`: populate `Full_Name`, `Age`, `Avatar`, `UnreadNotificationCount`, and top 5 `RecentNotifications` (ordered newest first).
- In `UserService.UpdateProfile`: load user via `_currentUser.FindUserAsync`, trim `Full_Name`, update `Age` and `Avatar` (if provided or explicitly cleared), call `_userManager.UpdateAsync(user, cancellationToken)`, audit log `"UpdateProfile"`, return `Response` with `ToResponseErrorType()` on failure.
- In `Easy_learn.WebApi/Controllers/UserController.cs`: add `[Authorize(Policy = PolicyNames.AuthenticatedUser)] [HttpPut("Profile")] public async Task<ActionResult<Response>> UpdateProfile([FromBody] UpdateProfileDto dto, CancellationToken cancellationToken)`.

- [ ] **Step 4: Run tests to verify they pass**

Run: `dotnet test tests/Easy_Learn.WebApi.Tests --filter "UserProfileApiTests|UserProfilePagingTests"`
Expected: PASS (all tests green).

- [ ] **Step 5: Commit**

```bash
git add Easy_Learn.Application/ Easy_Learn.Infrastructure/Repositories/ Easy_learn.WebApi/Controllers/UserController.cs tests/Easy_Learn.WebApi.Tests/UserProfileApiTests.cs
git commit -m "feat(api): add PUT api/User/Profile and enrich ProfileUserDto and answer links"
```

---

### Task 3: Backend Notification Read/Delete & Batch Favorites Endpoint

**Files:**
- Modify: `Easy_Learn.Application/DTOs/NotificationDto/GetNotificationDto.cs`
- Modify: `Easy_Learn.Application/Contracts/Repositories/INotificationRepository.cs`
- Modify: `Easy_Learn.Application/Contracts/Services/INotificationService.cs`
- Modify: `Easy_Learn.Application/Services/NotificationService.cs`
- Modify: `Easy_Learn.Infrastructure/Repositories/NotificationRepository.cs`
- Modify: `Easy_learn.WebApi/Controllers/NotificationController.cs`
- Modify: `Easy_Learn.Application/Contracts/Repositories/IFavoriteRepository.cs`
- Modify: `Easy_Learn.Application/Contracts/Services/IFavoriteService.cs`
- Modify: `Easy_Learn.Application/Services/FavoriteService.cs`
- Modify: `Easy_Learn.Infrastructure/Repositories/FavoriteRepository.cs`
- Modify: `Easy_learn.WebApi/Controllers/FavoriteController.cs`
- Test: `tests/Easy_Learn.WebApi.Tests/UserInboxAndFavoritesApiTests.cs`

**Interfaces:**
- Consumes: `NotificationEntity.IsRead` (Task 1)
- Produces:
  - `GetNotificationDto.IsRead` (`bool`)
  - `PUT api/Notification/{id:int}/Read` -> `204 NoContent` (or `404 NotFound` if not owned by caller)
  - `PUT api/Notification/ReadAll` -> `204 NoContent`
  - `DELETE api/Notification/{id:int}` -> `204 NoContent` (or `404 NotFound` if not owned by caller)
  - `GET api/Favorite/Courses` -> `200 OK` with `List<CourseListDto>` (single EF query, no N+1)

- [ ] **Step 1: Write the failing API tests (including cross-user IDOR check)**

```csharp
// tests/Easy_Learn.WebApi.Tests/UserInboxAndFavoritesApiTests.cs
// 1. Notification_MarkAsRead_And_Delete_ScopedToOwner_OtherUserGets404
//    - User A creates/receives notification N
//    - User B calls PUT /api/Notification/{N}/Read -> 404; DELETE /api/Notification/{N} -> 404
//    - User A calls PUT /api/Notification/{N}/Read -> 204; GET /api/Notification/GetByUser shows IsRead == true
//    - User A calls DELETE /api/Notification/{N} -> 204; GET /api/Notification/GetByUser no longer contains N
// 2. Notification_ReadAll_MarksAllCallerNotificationsRead
// 3. Favorite_GetCourses_ReturnsAllFavoriteCoursesInSingleQuery
//    - Seed 3 favorite courses for User A -> GET /api/Favorite/Courses returns 3 CourseListDto items
```

- [ ] **Step 2: Run tests to verify they fail**

Run: `dotnet test tests/Easy_Learn.WebApi.Tests --filter UserInboxAndFavoritesApiTests`
Expected: FAIL (404 / missing `IsRead` property).

- [ ] **Step 3: Implement repository, service, and controller methods**

- Add `public bool IsRead { get; set; }` to `GetNotificationDto` and project `IsRead = n.IsRead` in `NotificationRepository.GetByUser`.
- Add `Task<bool> MarkAsRead(string userId, int notificationId, CancellationToken cancellationToken = default)`, `Task MarkAllAsRead(string userId, CancellationToken cancellationToken = default)`, and `Task<bool> DeleteForUser(string userId, int notificationId, CancellationToken cancellationToken = default)` to `INotificationRepository`, `NotificationRepository` (using `ExecuteUpdateAsync` / `ExecuteDeleteAsync` filtered by `n.Id == notificationId && n.UserId == userId`), `INotificationService`, `NotificationService`, and `NotificationController`.
- Add `Task<List<CourseListDto>> GetCoursesByUser(string userId, CancellationToken cancellationToken = default)` to `IFavoriteRepository`, `FavoriteRepository` (joining `FavoriteEntity` to non-deleted `CourseEntity` in one `AsNoTracking()` query), `IFavoriteService`, `FavoriteService`, and `[HttpGet("Courses")]` on `FavoriteController`.

- [ ] **Step 4: Run tests to verify they pass**

Run: `dotnet test tests/Easy_Learn.WebApi.Tests --filter "UserInboxAndFavoritesApiTests|NotificationBroadcastTests"`
Expected: PASS.

- [ ] **Step 5: Commit**

```bash
git add Easy_Learn.Application/ Easy_Learn.Infrastructure/Repositories/ Easy_learn.WebApi/Controllers/ tests/Easy_Learn.WebApi.Tests/UserInboxAndFavoritesApiTests.cs
git commit -m "feat(api): add notification read/delete endpoints and batch favorite courses query"
```

---

### Task 4: UI Infrastructure (`PersianDateHelper`, `UserPanelMethods`, Avatar Upload, Unread Badge)

**Files:**
- Create: `Easy_Learn.UI/Helpers/PersianDateHelper.cs`
- Create: `Easy_Learn.UI/Services/Base/UserPanelMethods.cs`
- Create: `Easy_Learn.UI/ViewModels/UserVM/UpdateProfileVM.cs`
- Modify: `Easy_Learn.UI/ViewModels/UserVM/ProfileUserVM.cs`
- Modify: `Easy_Learn.UI/ViewModels/UserVM/GetNotificationVM.cs`
- Modify: `Easy_Learn.UI/ViewModels/QuestionCourseVM/GetAnswerQuestionListVM.cs` (add `QuestionCourseId`)
- Modify: `Easy_Learn.UI/MappingProfile.cs`
- Modify: `Easy_Learn.UI/Services/FileUpload/FileUploadService.cs`
- Modify: `Easy_Learn.UI/Services/NotificationBadgeService.cs`
- Test: `tests/Easy_Learn.UI.Tests/PersianDateHelperTests.cs`
- Test: `tests/Easy_Learn.UI.Tests/FileUploadServiceTests.cs` (add avatar tests)

**Interfaces:**
- Consumes: Task 2 & Task 3 API endpoints
- Produces:
  - `PersianDateHelper.ToJalaliDate(DateTimeOffset dt)` -> `"1405/09/30"`
  - `PersianDateHelper.ToJalaliDateTime(DateTimeOffset dt)` -> `"1405/09/30 - 14:20"`
  - `PersianDateHelper.ToRelativePersian(DateTimeOffset dt, DateTimeOffset? now = null)` -> `"همین حالا"` / `"۵ دقیقه پیش"` / `"۳ روز پیش"` / Jalali date
  - `PersianDateHelper.GetTehranGreeting(DateTimeOffset? now = null)` -> `(string Greeting, string Icon)`
  - `IClient` / `Client` partial methods in `UserPanelMethods.cs`:
    - `Task<UserProfileDetailDto> GetUserProfileFullAsync(CancellationToken ct = default)`
    - `Task<Response> UpdateUserProfileAsync(UpdateProfileRequestDto dto, CancellationToken ct = default)`
    - `Task<List<UserNotificationItemDto>> GetUserNotificationsFullAsync(CancellationToken ct = default)`
    - `Task MarkNotificationReadAsync(int id, CancellationToken ct = default)`
    - `Task MarkAllNotificationsReadAsync(CancellationToken ct = default)`
    - `Task DeleteNotificationAsync(int id, CancellationToken ct = default)`
    - `Task<List<CourseListVM>> GetFavoriteCoursesAsync(CancellationToken ct = default)`
  - `FileUploadService.AvatarImageDirectory`, `SaveAvatarAsync(IFormFile? file, CancellationToken ct = default)`, `DeleteAvatar(string? fileName)`
  - `INotificationBadgeService.Invalidate(ClaimsPrincipal user)` and unread-only count (`!n.IsRead`)

- [ ] **Step 1: Write the failing unit tests**

```csharp
// tests/Easy_Learn.UI.Tests/PersianDateHelperTests.cs
public class PersianDateHelperTests
{
    [Fact]
    public void ToJalaliDate_ConvertsKnownUtcDateToTehranJalali()
    {
        var utc = new DateTimeOffset(2026, 3, 21, 10, 0, 0, TimeSpan.Zero); // 1405/01/01
        Assert.Equal("1405/01/01", PersianDateHelper.ToJalaliDate(utc));
    }

    [Fact]
    public void ToRelativePersian_ReturnsExpectedBuckets()
    {
        var now = new DateTimeOffset(2026, 12, 21, 12, 0, 0, TimeSpan.Zero);
        Assert.Equal("همین حالا", PersianDateHelper.ToRelativePersian(now.AddSeconds(-20), now));
        Assert.Equal("5 دقیقه پیش", PersianDateHelper.ToRelativePersian(now.AddMinutes(-5), now));
        Assert.Equal("3 ساعت پیش", PersianDateHelper.ToRelativePersian(now.AddHours(-3), now));
        Assert.Equal("2 روز پیش", PersianDateHelper.ToRelativePersian(now.AddDays(-2), now));
    }
}
// Plus in tests/Easy_Learn.UI.Tests/FileUploadServiceTests.cs:
// SaveAvatarAsync_AcceptsValidPng_AndRejectsSpoofedExtensionOrTraversal
```

- [ ] **Step 2: Run tests to verify they fail**

Run: `dotnet test tests/Easy_Learn.UI.Tests --filter "PersianDateHelperTests|FileUploadServiceTests"`
Expected: FAIL (`PersianDateHelper` and `SaveAvatarAsync` do not exist).

- [ ] **Step 3: Implement `PersianDateHelper`, `UserPanelMethods`, `FileUploadService` avatar methods, updated ViewModels, and `NotificationBadgeService`**

- `PersianDateHelper`: resolve Tehran `TimeZoneInfo` (`Asia/Tehran` with fallback `Iran Standard Time` and UTC+03:30), format with `PersianCalendar`.
- `FileUploadService`: add `AvatarImageDirectory => Path.Combine(WebRoot, "Images", "avatars")`, `SaveAvatarAsync`, `DeleteAvatar`.
- `NotificationBadgeService`: call `_client.GetUserNotificationsFullAsync()`, count `items.Count(n => !n.IsRead)`, add `Invalidate(ClaimsPrincipal user)`.
- `UserPanelMethods.cs`: implement the 7 partial `IClient` / `Client` methods using `_httpClient` with `CancellationToken` forwarding and `EnsureSuccessStatusCode()` / `ApiException` mapping consistent with `UserManagementMethods.cs`.

- [ ] **Step 4: Run tests to verify they pass**

Run: `dotnet test tests/Easy_Learn.UI.Tests --filter "PersianDateHelperTests|FileUploadServiceTests"`
Expected: PASS.

- [ ] **Step 5: Commit**

```bash
git add Easy_Learn.UI/Helpers/PersianDateHelper.cs Easy_Learn.UI/Services/ Easy_Learn.UI/ViewModels/ Easy_Learn.UI/MappingProfile.cs tests/Easy_Learn.UI.Tests/
git commit -m "feat(ui): add PersianDateHelper, UserPanelMethods client, avatar upload, and unread badge"
```

---

### Task 5: Security Hardening — CSRF-Protected POST Deletes & `ChangePassword` Validation

**Files:**
- Modify: `Easy_Learn.UI/Controllers/QuestionsController.cs` (`Delete` -> `[HttpPost]`, `[ValidateAntiForgeryToken]`, optional `returnUrl`)
- Modify: `Easy_Learn.UI/Controllers/FavoriteController.cs` (`Remove` -> `[HttpPost]`, `[ValidateAntiForgeryToken]`)
- Modify: `Easy_Learn.UI/Controllers/CartController.cs` (`Delete` -> `[HttpPost]`, `[ValidateAntiForgeryToken]`)
- Modify: `Easy_Learn.UI/ViewModels/UserVM/ChangePasswordVM.cs`
- Modify: `Easy_Learn.UI/Controllers/UserController.cs` (`ChangePassword` `ModelState.IsValid` guard)
- Modify: `Easy_Learn.UI/Views/User/ChangePassword.cshtml`
- Create: `Easy_Learn.UI/wwwroot/js/pages/user-change-password.js`
- Modify: Any views linking to `Questions/Delete`, `Favorite/Remove`, or `Cart/Delete` (convert `<a ...>` to `<form method="post">` with `@Html.AntiForgeryToken()` and SweetAlert2 `data-confirm`)
- Test: `tests/Easy_Learn.UI.Tests/UserPanelSecurityTests.cs`

**Interfaces:**
- Produces:
  - `[HttpPost, ValidateAntiForgeryToken] QuestionsController.Delete(int Id, int? courseId = null, string? returnUrl = null)`
  - `[HttpPost, ValidateAntiForgeryToken] FavoriteController.Remove(int courseId)`
  - `[HttpPost, ValidateAntiForgeryToken] CartController.Delete(int Id)`
  - `ChangePasswordVM` with `[Required]` on `CurrentPassword`, `NewPassword`, `ConfirmNewPassword`, plus `[Compare(nameof(NewPassword))]`

- [ ] **Step 1: Write the failing security & validation tests**

```csharp
// tests/Easy_Learn.UI.Tests/UserPanelSecurityTests.cs
// 1. DestructiveActions_RequireHttpPost_And_ValidateAntiForgeryToken
//    - Reflect over QuestionsController.Delete, FavoriteController.Remove, CartController.Delete
//    - Assert each has [HttpPostAttribute] and [ValidateAntiForgeryTokenAttribute]
// 2. ChangePassword_InvalidModelState_ReturnsViewWithoutCallingApi
//    - Add ModelError on ConfirmNewPassword -> assert _client.ChangePasswordAsync is NOT called and ViewResult returned
```

- [ ] **Step 2: Run tests to verify they fail**

Run: `dotnet test tests/Easy_Learn.UI.Tests --filter UserPanelSecurityTests`
Expected: FAIL (actions are GET / missing `[ValidateAntiForgeryToken]`, `ChangePassword` calls API when invalid).

- [ ] **Step 3: Harden destructive endpoints, update forms across views, and upgrade `ChangePassword`**

- Convert `QuestionsController.Delete`, `FavoriteController.Remove`, and `CartController.Delete` to `[HttpPost]` + `[ValidateAntiForgeryToken]`. In `QuestionsController.Delete`, honor `Url.IsLocalUrl(returnUrl)` so deleting from `User/Questions` returns to `/User/Questions`.
- Grep `Easy_Learn.UI/Views/` for `asp-action="Delete"` (Questions & Cart) and `asp-action="Remove"` (Favorite) and replace every link with a POST form carrying `@Html.AntiForgeryToken()` and `data-confirm`.
- Add Persian validation attributes and `ConfirmNewPassword` to `ChangePasswordVM`; guard `UserController.ChangePassword` POST with `if (!ModelState.IsValid) return View(vM);`.
- Update `Views/User/ChangePassword.cshtml` with `ConfirmNewPassword`, show/hide password toggle buttons (`password-toggle.js`), hidden empty validation summary, and live strength meter (`user-change-password.js`).

- [ ] **Step 4: Run tests to verify they pass**

Run: `dotnet test tests/Easy_Learn.UI.Tests --filter "UserPanelSecurityTests|UiInteractivityControllerTests"`
Expected: PASS.

- [ ] **Step 5: Commit**

```bash
git add Easy_Learn.UI/Controllers/ Easy_Learn.UI/ViewModels/UserVM/ChangePasswordVM.cs Easy_Learn.UI/Views/ Easy_Learn.UI/wwwroot/js/pages/user-change-password.js tests/Easy_Learn.UI.Tests/UserPanelSecurityTests.cs
git commit -m "fix(security): require POST+antiforgery on user deletes and harden ChangePassword"
```

---

### Task 6: Unified `_LayoutUser` Shell, Live Badges, `Ctrl+K` Command Palette & CSS Cleanup

**Files:**
- Modify: `Easy_Learn.UI/Views/Shared/_LayoutUser.cshtml`
- Modify: `Easy_Learn.UI/Views/Cart/ShowCart.cshtml` (set `Layout = "~/Views/Shared/_LayoutUser.cshtml"`)
- Modify: `Easy_Learn.UI/Views/Cart/OrderHistory.cshtml` (set `Layout = "~/Views/Shared/_LayoutUser.cshtml"`)
- Modify: `Easy_Learn.UI/Views/Cart/OrderHistoryDetail.cshtml` (set `Layout = "~/Views/Shared/_LayoutUser.cshtml"`)
- Create: `Easy_Learn.UI/wwwroot/js/pages/user-command-palette.js`
- Modify: `Easy_Learn.UI/wwwroot/CSS/user-dashboard.css` (remove dead `.uds-hero*` / `.uds-stats*` / `.uds-panel*` / `.uds-quick-*`, add Bento Studio + Command Palette + Sidebar Badge styles)
- Modify: `Easy_Learn.UI/wwwroot/CSS/dark-mode.css` (dark-mode parity for Bento & Command Palette)

**Interfaces:**
- Consumes: `INotificationBadgeService.GetUnreadCountAsync`, `ICartBadgeService.GetItemCountAsync` (Task 4)
- Produces:
  - Unified `_LayoutUser` shell with topbar search trigger (`Ctrl+K` / `⌘K`), live unread notification & cart badges in sidebar, and accessible modal command palette (`#udCommandPalette`).

- [ ] **Step 1: Verify Cart & OrderHistory layout wiring and remove unused `_client` in `_LayoutUser.cshtml`**

Update `_LayoutUser.cshtml`:
- Remove unused `@inject IClient _client`; inject `INotificationBadgeService` and `ICartBadgeService` and fetch counts in parallel via `Task.WhenAll`.
- Render compact pill badges on `اعلانات` (when unread > 0) and `سبد خرید` (when cart > 0).
- Add `aria-hidden="true"` to all decorative icons.
- Add topbar `جستجوی سریع (Ctrl+K)` button and `#udCommandPalette` dialog markup with instant filtering over all user panel pages + quick actions.
- Set `Layout = "~/Views/Shared/_LayoutUser.cshtml";` in `ShowCart.cshtml`, `OrderHistory.cshtml`, and `OrderHistoryDetail.cshtml` (removing their redundant `@section css` `user-dashboard.css` link since `_LayoutUser` already loads it).

- [ ] **Step 2: Create `wwwroot/js/pages/user-command-palette.js` and clean up `user-dashboard.css` + `dark-mode.css`**

- `user-command-palette.js`: opens on `Ctrl+K` / `Meta+K` or button click, supports `ArrowUp`/`ArrowDown`/`Enter`/`Escape`, filters Persian/English labels, and navigates cleanly.
- Remove unused legacy `.uds-hero*`, `.uds-stats*`, `.uds-panel*`, `.uds-quick-*` blocks from `user-dashboard.css`; add `.ud-bento*`, `.ud-ring*`, `.ud-cmd*`, `.uds-nav-badge`, `.ud-strength*` styles with dark-mode rules in `dark-mode.css`.

- [ ] **Step 3: Build UI project and run existing UI tests**

Run: `dotnet build Easy_Learn.UI && dotnet test tests/Easy_Learn.UI.Tests`
Expected: Build succeeds with 0 errors and all UI tests PASS.

- [ ] **Step 4: Commit**

```bash
git add Easy_Learn.UI/Views/Shared/_LayoutUser.cshtml Easy_Learn.UI/Views/Cart/ Easy_Learn.UI/wwwroot/js/pages/user-command-palette.js Easy_Learn.UI/wwwroot/CSS/
git commit -m "feat(ui): unify user dashboard shell, live badges, Ctrl+K palette, and clean CSS"
```

---

### Task 7: Creative Bento Dashboard Home (`Views/User/Index.cshtml`)

**Files:**
- Modify: `Easy_Learn.UI/Controllers/UserController.cs` (`Index` uses `GetUserProfileFullAsync` + `UploadAvatar` POST endpoint)
- Modify: `Easy_Learn.UI/Views/User/Index.cshtml`
- Create: `Easy_Learn.UI/wwwroot/js/pages/user-dashboard.js`
- Test: `tests/Easy_Learn.UI.Tests/UserDashboardControllerTests.cs`

**Interfaces:**
- Consumes: `GetUserProfileFullAsync`, `UpdateUserProfileAsync`, `MarkNotificationReadAsync`, `PersianDateHelper`, `FileUploadService.SaveAvatarAsync` (Tasks 4 & 6)
- Produces:
  - Asymmetric Bento Workspace on `User/Index`:
    1. **Learner Spotlight Card**: Jalali date + Tehran greeting, real avatar image (or initial monogram) with working upload modal (`POST /User/UploadAvatar` with live preview & validation), and an SVG **Learning Milestone Ring** (level/progress computed from owned courses, questions, answers, and comments — zero duplicated KPI rows).
    2. **My Courses Shelf**: Owned courses grid with client-side instant filter input, fallback thumbnail, and direct resume link.
    3. **Unified Activity Feed**: Single filterable timeline (`همه` / `پرسش‌ها` / `پاسخ‌ها` / `نظرات`) with clickable Answers linking to `/Question/{QuestionCourseId}`, Comments linking to `/Home/Details/{CourseId}`, and Jalali dates.
    4. **Inbox Preview Card**: Latest unread notifications with 1-click AJAX "خواندم" (`POST /User/MarkNotificationRead`).

- [ ] **Step 1: Write the failing controller tests**

```csharp
// tests/Easy_Learn.UI.Tests/UserDashboardControllerTests.cs
// 1. Index_HandlesNullCollectionsGracefully_AndPopulatesProfileViewModel
// 2. UploadAvatar_InvalidFile_SetsErrorTempData_AndDoesNotCallUpdateApi
// 3. UploadAvatar_ValidPng_SavesAvatar_CallsUpdateProfile_AndDeletesOldAvatar
```

- [ ] **Step 2: Run tests to verify they fail**

Run: `dotnet test tests/Easy_Learn.UI.Tests --filter UserDashboardControllerTests`
Expected: FAIL (`UploadAvatar` action does not exist).

- [ ] **Step 3: Implement `UserController.Index` / `UploadAvatar`, rebuild `Views/User/Index.cshtml`, and add `user-dashboard.js`**

- In `UserController`: inject `FileUploadService` and `INotificationBadgeService`; update `Index()` to call `_client.GetUserProfileFullAsync(ct)`; add `[HttpPost, ValidateAntiForgeryToken] UploadAvatar(IFormFile? avatarFile)` that validates via `FileUploadService.SaveAvatarAsync`, persists via `UpdateUserProfileAsync`, deletes old avatar on success (or deletes newly uploaded file if API fails), and redirects to `Index`.
- Rebuild `Views/User/Index.cshtml` as the Editorial Learning Studio Bento grid (null-safe on all lists, Jalali dates via `PersianDateHelper`, valid HTML nesting for rich-text snippets).
- Add `wwwroot/js/pages/user-dashboard.js` for live course search, unified activity chip filtering, avatar file preview before submit, and AJAX inline mark-as-read.

- [ ] **Step 4: Run tests to verify they pass**

Run: `dotnet test tests/Easy_Learn.UI.Tests --filter UserDashboardControllerTests`
Expected: PASS.

- [ ] **Step 5: Commit**

```bash
git add Easy_Learn.UI/Controllers/UserController.cs Easy_Learn.UI/Views/User/Index.cshtml Easy_Learn.UI/wwwroot/js/pages/user-dashboard.js tests/Easy_Learn.UI.Tests/UserDashboardControllerTests.cs
git commit -m "feat(ui): build Bento Learning Studio dashboard home with working avatar upload"
```

---

### Task 8: Real Profile Editing (`Views/User/Edit.cshtml`)

**Files:**
- Modify: `Easy_Learn.UI/Controllers/UserController.cs` (`Edit` GET/POST)
- Modify: `Easy_Learn.UI/Views/User/Edit.cshtml`
- Test: `tests/Easy_Learn.UI.Tests/UserProfileEditTests.cs`

**Interfaces:**
- Consumes: `GetUserProfileFullAsync`, `UpdateUserProfileAsync`, `FileUploadService.SaveAvatarAsync` (Tasks 4 & 7)
- Produces:
  - Working `GET/POST User/Edit` editing `Full_Name`, `Age`, and optional `AvatarFile`, refreshing the `ClaimTypes.GivenName` cookie claim on success so the dashboard greeting updates immediately without re-login.

- [ ] **Step 1: Write the failing controller tests**

```csharp
// tests/Easy_Learn.UI.Tests/UserProfileEditTests.cs
// 1. Edit_Post_ValidModel_CallsUpdateUserProfileAsync_AndRedirectsWithSuccessTempData
// 2. Edit_Post_InvalidModel_ReturnsViewWithoutCallingApi
// 3. Edit_Post_ApiFailure_AddsModelError_AndReturnsView
```

- [ ] **Step 2: Run tests to verify they fail**

Run: `dotnet test tests/Easy_Learn.UI.Tests --filter UserProfileEditTests`
Expected: FAIL (`Edit` POST currently sets `TempData["Warning"]` and never calls `UpdateUserProfileAsync`).

- [ ] **Step 3: Implement `UserController.Edit` GET/POST and rebuild `Views/User/Edit.cshtml`**

- `Edit()` GET: load `GetUserProfileFullAsync` and map to `UpdateProfileVM` (`Email`, `Full_Name`, `Age`, `CurrentAvatar`).
- `Edit(UpdateProfileVM vm)` POST: validate `ModelState`, optionally upload new `AvatarFile` via `FileUploadService.SaveAvatarAsync`, call `UpdateUserProfileAsync`, clean up old avatar on success, refresh `ClaimTypes.GivenName` via `HttpContext.SignInAsync`, set `TempData["Success"]`, and redirect to `Index`.
- `Views/User/Edit.cshtml`: display live avatar preview (photo or initial of `Full_Name`), real editable `Full_Name`, `Age`, avatar upload input, read-only `Email`, validation messages, and a real primary Submit button; remove dead `ViewBag.Message`.

- [ ] **Step 4: Run tests to verify they pass**

Run: `dotnet test tests/Easy_Learn.UI.Tests --filter UserProfileEditTests`
Expected: PASS.

- [ ] **Step 5: Commit**

```bash
git add Easy_Learn.UI/Controllers/UserController.cs Easy_Learn.UI/Views/User/Edit.cshtml tests/Easy_Learn.UI.Tests/UserProfileEditTests.cs
git commit -m "feat(ui): implement real profile editing with avatar upload and claim refresh"
```

---

### Task 9: Q&A Real Tabs + Comments Page Fix

**Files:**
- Modify: `Easy_Learn.UI/Controllers/UserController.cs` (`Questions` parallel `Task.WhenAll`)
- Modify: `Easy_Learn.UI/Views/User/Questions.cshtml`
- Modify: `Easy_Learn.UI/wwwroot/js/pages/user-questions.js`
- Modify: `Easy_Learn.UI/Views/User/Comments.cshtml`
- Create: `Easy_Learn.UI/wwwroot/js/pages/user-comments.js`
- Test: `tests/Easy_Learn.UI.Tests/UserQuestionsAndCommentsTests.cs`

**Interfaces:**
- Consumes: `GetAnswerQuestionListVM.QuestionCourseId` (Task 4), POST `QuestionsController.Delete` (Task 5), `PersianDateHelper` (Task 4)
- Produces:
  - Parallel Q&A fetching (`Task.WhenAll`), null-safe counts, real ARIA tab switching (`role="tablist"` / `hidden` panels), clickable answer cards linking to `/Question/{QuestionCourseId}`, POST delete forms with `returnUrl="/User/Questions"`.
  - `Views/User/Comments.cshtml` loading `~/CSS/comments.css` (correct uppercase `CSS`), displaying a course link badge per comment, and loading `~/js/pages/user-comments.js` so edit, delete, react, and reply work without `ReferenceError`.

- [ ] **Step 1: Write the failing tests**

```csharp
// tests/Easy_Learn.UI.Tests/UserQuestionsAndCommentsTests.cs
// 1. Questions_FetchesQuestionsAndAnswersInParallel_AndHandlesNullGracefully
// 2. Comments_View_ReferencesUppercaseCssPath_AndLoadsUserCommentsScript
//    (asserts Easy_Learn.UI/Views/User/Comments.cshtml contains "~/CSS/comments.css" and "user-comments.js")
```

- [ ] **Step 2: Run tests to verify they fail**

Run: `dotnet test tests/Easy_Learn.UI.Tests --filter UserQuestionsAndCommentsTests`
Expected: FAIL (`Comments.cshtml` currently has `~/css/comments.css` and no `user-comments.js`).

- [ ] **Step 3: Update `UserController.Questions`, `Views/User/Questions.cshtml`, `user-questions.js`, `Views/User/Comments.cshtml`, and create `user-comments.js`**

- In `UserController.Questions`: run `GetForUser2Async` and `GetForUserAsync` concurrently via `Task.WhenAll`.
- In `Views/User/Questions.cshtml`: null-coalesce `Model?.GetQuestions` and `Model?.GetAnswers`, convert pills into real tab buttons switching `#questions-panel` / `#answers-panel`, add Jalali dates, link each answer to `/Question/@item.QuestionCourseId`, and use POST delete form with `returnUrl` + `data-confirm`.
- In `Views/User/Comments.cshtml`: fix `~/CSS/comments.css`, add a header link to `/Home/Details/@comment.CourseId` above each comment card, and include `@section Scripts { <script src="~/js/pages/user-comments.js" asp-append-version="true"></script> }`.
- In `wwwroot/js/pages/user-comments.js`: wire `edit`, `Delete`, `addReaction`, `toggleReplyForm`, `submitReply`, and `deleteReply` against `CommentsController` endpoints with antiforgery token and SweetAlert2 confirmation.

- [ ] **Step 4: Run tests to verify they pass**

Run: `dotnet test tests/Easy_Learn.UI.Tests --filter UserQuestionsAndCommentsTests`
Expected: PASS.

- [ ] **Step 5: Commit**

```bash
git add Easy_Learn.UI/Controllers/UserController.cs Easy_Learn.UI/Views/User/Questions.cshtml Easy_Learn.UI/Views/User/Comments.cshtml Easy_Learn.UI/wwwroot/js/pages/user-questions.js Easy_Learn.UI/wwwroot/js/pages/user-comments.js tests/Easy_Learn.UI.Tests/UserQuestionsAndCommentsTests.cs
git commit -m "fix(ui): switch Q&A to real tabs with parallel fetch and fix Comments CSS/JS"
```

---

### Task 10: Notifications Inbox, Batch Favorites & Order History Polish

**Files:**
- Modify: `Easy_Learn.UI/Controllers/UserController.cs` (`/Notifications` route + `/Noifications` redirect + `MarkNotificationRead`, `MarkAllNotificationsRead`, `DeleteNotification` POST actions)
- Modify: `Easy_Learn.UI/Views/User/Notifications.cshtml`
- Modify: `Easy_Learn.UI/wwwroot/js/pages/user-notifications.js`
- Modify: `Easy_Learn.UI/Controllers/FavoriteController.cs` (use `GetFavoriteCoursesAsync` batch call)
- Modify: `Easy_Learn.UI/Views/Favorite/Index.cshtml` (image fallback, 1-click Add to Cart POST form, POST Remove form)
- Modify: `Easy_Learn.UI/Views/Cart/OrderHistory.cshtml` (fix paginated row index + Jalali dates)
- Modify: `Easy_Learn.UI/Views/Cart/OrderHistoryDetail.cshtml` (clickable course links + Jalali date + remove inline style)
- Test: `tests/Easy_Learn.UI.Tests/UserNotificationsFavoritesOrdersTests.cs`

**Interfaces:**
- Consumes: Task 3 & Task 4 API/client methods, `PersianDateHelper`, `INotificationBadgeService.Invalidate`
- Produces:
  - `GET /Notifications` (primary) and `GET /Noifications` (redirect to `/Notifications`)
  - `POST User/MarkNotificationRead`, `POST User/MarkAllNotificationsRead`, `POST User/DeleteNotification` (all invalidate `INotificationBadgeService`)
  - Single-call `FavoriteController.Index()` using `GetFavoriteCoursesAsync`

- [ ] **Step 1: Write the failing tests**

```csharp
// tests/Easy_Learn.UI.Tests/UserNotificationsFavoritesOrdersTests.cs
// 1. Notifications_LegacyTypoRoute_RedirectsToNotifications
// 2. MarkNotificationRead_CallsClient_AndInvalidatesBadgeCache
// 3. FavoriteIndex_UsesSingleBatchCall_InsteadOfPerCourseGet
//    - Verify GetFavoriteCoursesAsync called once and CourseGETAsync called 0 times
```

- [ ] **Step 2: Run tests to verify they fail**

Run: `dotnet test tests/Easy_Learn.UI.Tests --filter UserNotificationsFavoritesOrdersTests`
Expected: FAIL (route typo still primary, `FavoriteController.Index` still calls `GetByUser3Async` + `CourseGETAsync`).

- [ ] **Step 3: Implement Notifications inbox, batch Favorites, and Order History fixes**

- `UserController`: change `[Route("Noifications")]` to `[Route("Notifications")]`, add `[HttpGet, Route("Noifications")] public IActionResult LegacyNotificationsRedirect() => RedirectPermanent("/Notifications");`, add `[HttpPost, ValidateAntiForgeryToken]` actions `MarkNotificationRead(int id)`, `MarkAllNotificationsRead()`, and `DeleteNotification(int id)` (returning JSON when `X-Requested-With: fetch`, else redirecting to `Notifications`, and invalidating `INotificationBadgeService`).
- `Views/User/Notifications.cshtml` + `user-notifications.js`: use real `!item.IsRead` for unread highlight/badge, add category filter chips (`همه`, `خوانده‌نشده`, `دوره و خرید`, `پرسش و نظر`, `سیستمی`), plain-text length check (`Regex.Replace(html, "<.*?>", "").Length > 260`) for clamping, Jalali relative/exact timestamps, single-item "خواندم" & "حذف" buttons, "خواندن همه" button, and SweetAlert2 `data-confirm` (removing native `onsubmit="return confirm(...)"`).
- `FavoriteController.Index()`: replace N+1 loop with `await _client.GetFavoriteCoursesAsync(HttpContext.RequestAborted)`.
- `Views/Favorite/Index.cshtml`: add fallback thumbnail (`onerror`), 1-click "افزودن به سبد خرید" POST form (`Cart/AddToCart`), and POST Remove form with `data-confirm`.
- `Views/Cart/OrderHistory.cshtml`: compute `var i = ((Model.Page - 1) * Model.PageSize) + 1;` and format `BuyTime` via `PersianDateHelper.ToJalaliDate`.
- `Views/Cart/OrderHistoryDetail.cshtml`: link each course name to `Home/Details/@course.Id`, format `FinalyTime` via `PersianDateHelper.ToJalaliDateTime`, and replace inline `style="font-size:0.85rem;"` with CSS class.

- [ ] **Step 4: Run full test suite to verify everything passes**

Run: `dotnet test`
Expected: All tests in `Easy_Learn.WebApi.Tests` and `Easy_Learn.UI.Tests` PASS with 0 failures.

- [ ] **Step 5: Commit**

```bash
git add Easy_Learn.UI/ Easy_Learn.WebApi/ tests/Easy_Learn.UI.Tests/UserNotificationsFavoritesOrdersTests.cs
git commit -m "feat(ui): upgrade notifications inbox, batch favorites, and order history polish"
```
