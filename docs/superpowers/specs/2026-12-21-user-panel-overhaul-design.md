# User Panel Overhaul ("Editorial Learning Studio") Design Spec

**Date:** 2026-12-21
**Status:** Approved
**Scope:** Full-stack (`Easy_Learn.Domain`, `Easy_Learn.Application`, `Easy_Learn.Infrastructure`, `Easy_learn.WebApi`, `Easy_Learn.UI`, `tests/Easy_Learn.WebApi.Tests`, `tests/Easy_Learn.UI.Tests`)

---

## 1. Intent & Why

The EasyLearn user dashboard currently has broken functionality (non-functional Edit Profile page, dead avatar upload modal, broken comment action buttons, 404 lowercase CSS path on Linux, typoed `/Noifications` route), security issues (CSRF-vulnerable GET delete/remove endpoints in Questions, Favorites, and Cart), performance bottlenecks (N+1 sequential course fetches in Favorites), and visual/UX fragmentation (Cart and Order History kick users out of `_LayoutUser`, duplicated KPI stats on the home page, Gregorian dates in a Persian RTL UI, scroll-only Q&A tabs).

This overhaul fixes every defect and transforms the user panel into an **Editorial Learning Studio ("استودیو یادگیری")**—a cohesive, fast, RTL-first workspace where learners manage their courses, activity, inbox, profile, and orders without leaving the dashboard shell.

## 2. Goals, Non-Goals & Anti-Goals

### Goals
- **Unified Dashboard Shell**: Every user-panel route—including `Cart/ShowCart`, `Cart/OrderHistory`, and `Cart/OrderHistoryDetail`—renders inside `_LayoutUser.cshtml` with live sidebar badge counts (unread notifications, cart items) and a `Ctrl+K` quick-command palette.
- **Real Profile & Avatar Management**: Add `Avatar` to `UserEntity`, expose `PUT api/User/Profile`, wire `FileUploadService.SaveAvatarAsync` in UI, and make both `User/Edit` and the avatar uploader genuinely persist changes and refresh user claims.
- **Hardened Security & Validation**: Convert all destructive GET actions (`Questions/Delete`, `Favorite/Remove`, `Cart/Delete`) to `[HttpPost]` + `[ValidateAntiForgeryToken]` forms; add `ConfirmNewPassword`, DataAnnotations validation, `ModelState.IsValid` guard, show/hide toggle, and live strength meter to `ChangePassword`.
- **Real Notification Inbox**: Add `IsRead` to `NotificationEntity`, expose `PUT api/Notification/{id}/Read`, `PUT api/Notification/ReadAll`, and `DELETE api/Notification/{id}`, fix the `/Notifications` route (keeping `/Noifications` as a redirect alias so old links don't 404), add category filter chips, plain-text clamp logic, and SweetAlert2 confirmations.
- **Fast Favorites & Rich Q&A / Comments**: Replace Favorites N+1 calls with `GET api/Favorite/Courses`, add image fallbacks and 1-click "Add to Cart"; add `QuestionCourseId` to `GetAnswerQuestionListDto` so answers link directly to their question; switch Q&A to real tabs with parallel API fetching; fix `~/CSS/comments.css` casing and load comment interaction scripts on `User/Comments` with course links.
- **Creative Editorial Learning Studio Home (`User/Index`)**: Replace duplicated hero/ledger stats with an asymmetric Bento workspace: Learner Spotlight with Jalali greeting + milestone ring, searchable My Courses shelf, unified filterable Activity feed (Questions + clickable Answers + Comments), and live Inbox Preview with 1-click mark-read.
- **Jalali Dates & Clean CSS**: Add a lightweight `PersianDateHelper` (using `System.Globalization.PersianCalendar` + Tehran time) across all user dashboard views, remove dead legacy `.uds-hero*` / `.uds-stats*` / `.uds-panel*` / `.uds-quick-*` CSS, and maintain full dark-mode parity.

### Non-Goals
- No changes to Admin or Teacher dashboard layouts/flows.
- No video-level lesson progress tracking (new DB schema for per-video watch timestamps is out of scope; the milestone ring is derived from existing owned courses, questions, answers, and comments).
- No third-party NuGet packages for Jalali formatting (use built-in `System.Globalization.PersianCalendar`).

### Anti-Goals
- Breaking existing public site routes or `ServiceClient.cs` generated code (extend `IClient` / `Client` via partial classes in `Easy_Learn.UI/Services/Base/` following repo convention).
- Leaving any destructive action callable via HTTP GET.
- Shipping hardcoded Gregorian dates or unverified inline `onclick` handlers that throw `ReferenceError`.

## 3. Global Constraints

- **Framework & Language**: .NET / ASP.NET Core MVC + WebApi, EF Core, Persian RTL (`lang="fa" dir="rtl"`), Bootstrap 5.3 RTL, FontAwesome 6.4, SweetAlert2.
- **API Client Pattern**: Add new UI-to-API methods in partial class `Easy_Learn.UI/Services/Base/UserPanelMethods.cs` (do not hand-edit `ServiceClient.cs`).
- **Time & Calendar**: Use `PersianCalendar` with Iran Standard Time (`Asia/Tehran`, fallback `Iran Standard Time` on Windows) for all dashboard display dates; keep `DateTime.UtcNow` in DB storage.
- **File Uploads**: Store user avatars under `wwwroot/Images/avatars/` via `FileUploadService.SaveAvatarAsync` (same allowlist: jpg/jpeg/png/webp, magic-byte check, max 5 MB; delete previous avatar on replacement).
- **CSS & Dark Mode**: Scope all new user-panel styles under `.ud-shell` in `wwwroot/CSS/user-dashboard.css` (and dark overrides in `wwwroot/CSS/dark-mode.css`); remove orphaned `.uds-*` dashboard-home rules.
- **Backward Compatibility**: Keep `[Route("Notifications")]` as primary and redirect `/Noifications` (301/302) to `/Notifications`.

## 4. Approaches Considered

1. **UI-Only Cosmetic Refresh**: Restyle existing Razor views, hide Edit Profile and Avatar modal, keep N+1 favorites and fake 48-hour "new" notifications.
   - *Trade-off*: Fast, zero DB migrations, but leaves core features stubbed/broken and fails the user's goal of meaningful improvements.
2. **Full-Stack Editorial Learning Studio (Selected)**: Add minimal, surgical schema/API extensions (`UserEntity.Avatar`, `NotificationEntity.IsRead`, `PUT api/User/Profile`, `GET api/Favorite/Courses`, notification read/delete endpoints, `QuestionCourseId` on answers) and rebuild the user dashboard UI around a unified `_LayoutUser` shell, Bento workspace, Jalali dates, `Ctrl+K` palette, and CSRF-safe forms.
   - *Trade-off*: Touches both WebApi and UI with one EF Core migration, but eliminates every stub, N+1, and security bug cleanly.
3. **SPA / Blazor Rewrite of User Panel**: Replace Razor views with a client-side framework.
   - *Trade-off*: Unnecessary complexity and breaks parity with the rest of the ASP.NET Core MVC app.

## 5. Key Architectural Decisions

- **EF Core Migration (`AddUserAvatarAndNotificationReadState`)**:
  - `UserEntity.Avatar` (`string?`, max length 260).
  - `NotificationEntity.IsRead` (`bool`, default `false`).
- **DTO & API Extensions**:
  - `ProfileUserDto`: add `Full_Name`, `Age`, `Avatar`, `UnreadNotificationCount`, and `List<GetNotificationDto>? RecentNotifications`.
  - `UpdateProfileDto` (`Full_Name`, `Age`, `Avatar`): `PUT api/User/Profile`.
  - `GetAnswerQuestionListDto`: add `int QuestionCourseId` (populated from `AnswerQuestionEntity.QuestionCourseId`).
  - `GetNotificationDto`: add `bool IsRead`.
  - `NotificationController`: add `PUT api/Notification/{id:int}/Read`, `PUT api/Notification/ReadAll`, `DELETE api/Notification/{id:int}` (all scoped to current user).
  - `FavoriteController`: add `GET api/Favorite/Courses` returning `List<CourseListDto>` in a single EF Core query.
- **UI Architecture**:
  - `PersianDateHelper` static helper in `Easy_Learn.UI/Helpers/PersianDateHelper.cs`.
  - `UserPanelMethods.cs` partial client in `Easy_Learn.UI/Services/Base/UserPanelMethods.cs`.
  - `INotificationBadgeService` updated to count `IsRead == false` and expose `Invalidate(ClaimsPrincipal user)`.
  - Dedicated lightweight JS modules: `wwwroot/js/pages/user-command-palette.js` (`Ctrl+K` modal), `wwwroot/js/pages/user-dashboard.js` (course filter, unified activity filter, inline mark-read, avatar preview), `wwwroot/js/pages/user-change-password.js` (strength meter + toggle), `wwwroot/js/pages/user-questions.js` (real tab switcher), `wwwroot/js/pages/user-notifications.js` (category filter + plain-text clamp + AJAX mark-read), `wwwroot/js/pages/user-comments.js` (self-contained edit/delete/reaction/reply handlers for dashboard comments).
