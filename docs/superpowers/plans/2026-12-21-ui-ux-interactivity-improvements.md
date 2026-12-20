# EasyLearn UI/UX & Interactivity Improvement Plan

**Goal:** Unify the Easy Notebook visual identity across light/dark modes with WCAG AA contrast, add responsive interactive workflows across public pages and dashboards, replace hardcoded homepage statistics with real API counts, and keep strict CSP + RTL compliance.

## Decisions
- `antislop` mode: `during` (session override)
- Scope: All 6 phases in order
- Homepage stats: Real API-backed numbers (courses, categories, free courses)
- `#avatarModal` and footer `href="#"` links: Leave untouched per user choice

## Phases
1. **Phase 1:** Design token unification, dark mode harmony, WCAG AA contrast fixes, base-layer accessibility affordances, skip links across all layouts & auth views.
2. **Phase 2:** Interactive header (`aria-current`, live notification & cart badges via `CartBadgeService`, expandable quick course search `/Course/QuickSearch`), `ui-interactions.js` shared helpers, Back-to-Top button, real homepage stats & hero/media perf attributes.
3. **Phase 3:** Progressive AJAX course catalog (`_CourseCatalogResults.cshtml`), skeleton loading cards, per-chip filter removal, emoji removal, mobile slide-over Filter Drawer, full-card clickable course partial.
4. **Phase 4:** Course detail favorite toggle (AJAX), copy-link share button, sticky section/enroll bar with scrollspy, smarter video accordion with localStorage progress & auto-pause, hardened SignalR (`withAutomaticReconnect`, loading states, `#errors` fix, `aria-pressed`).
5. **Phase 5:** Replace native `confirm()` with themed SweetAlert2 `data-confirm`, remove redundant TempData alerts, prevent double form submissions, instant Q&A filter bar, hardened `answer.js`, opt-in unsaved-changes guard.
6. **Phase 6:** Accessible dashboard sidebar drawer controller (semantic button in Teacher panel, backdrop, Escape, `aria-expanded`, `aria-current`), User dashboard tab hash persistence, Admin sales chart interactive tooltip & course grid live filter.

## Verification
- `dotnet test tests/Easy_Learn.UI.Tests/Easy_Learn.UI.Tests.csproj` (existing 68 + new unit tests)
- Python WCAG 2.x contrast check across all updated light/dark tokens
- Full code/markup verification and `antislop` Delivery Gate checklists
