using Easy_Learn.UI.Authorization;
using Easy_Learn.UI.Services;
using Easy_Learn.UI.Services.Base;
using Easy_Learn.UI.ViewModels.AdminVM;
using Easy_Learn.UI.ViewModels.Common;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Easy_Learn.UI.Areas.Admin.Controllers
{
    [Area("Admin")]
    [Authorize(Policy = PolicyNames.AdminOnly)]
    public class ContactController : Controller
    {
        private readonly IClient _client;
        private readonly IUiErrorReporter _errorReporter;

        public ContactController(IClient client, IUiErrorReporter errorReporter)
        {
            _client = client;
            _errorReporter = errorReporter;
        }

        public async Task<ActionResult> Index(
            int page = 1,
            int pageSize = 10,
            string? search = null,
            string? status = null,
            CancellationToken cancellationToken = default)
        {
            PagedVM<AdminContactListVM> paged;
            try
            {
                paged = await _client.AdminContactsAsync(page, pageSize, search, status, cancellationToken);
            }
            catch (Exception ex)
            {
                _errorReporter.Report(ex, "مدیریت پیام‌های تماس — دریافت لیست", $"page={page}, status={status}, search={search}");
                paged = new PagedVM<AdminContactListVM>();
                ViewBag.Error = "دریافت لیست پیام‌های تماس با خطا مواجه شد.";
            }

            ViewBag.Search = search ?? string.Empty;
            ViewBag.Status = status ?? string.Empty;

            ViewData["RouteValues"] = new Dictionary<string, string>
            {
                ["pageSize"] = pageSize.ToString(),
                ["search"] = search ?? string.Empty,
                ["status"] = status ?? string.Empty
            };

            return View(new PagedViewModel<AdminContactListVM>(paged.Items, paged.Page, paged.PageSize, paged.TotalCount));
        }

        public async Task<ActionResult> Details(int id, CancellationToken cancellationToken = default)
        {
            try
            {
                var detail = await _client.AdminContactDetailAsync(id, cancellationToken);
                if (detail == null)
                {
                    TempData["Error"] = "پیام تماس مورد نظر یافت نشد.";
                    return RedirectToAction(nameof(Index));
                }

                return View(detail);
            }
            catch (Exception ex)
            {
                _errorReporter.Report(ex, "مدیریت پیام‌های تماس — جزئیات", $"id={id}");
                TempData["Error"] = "دریافت جزئیات پیام با خطا مواجه شد.";
                return RedirectToAction(nameof(Index));
            }
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<ActionResult> Reply(int id, string? replyMessage, CancellationToken cancellationToken = default)
        {
            if (string.IsNullOrWhiteSpace(replyMessage) || replyMessage.Trim().Length < 5)
            {
                TempData["Error"] = "متن پاسخ باید حداقل ۵ نویسه باشد.";
                return RedirectToAction(nameof(Details), new { id });
            }

            try
            {
                var response = await _client.AdminReplyContactAsync(id, replyMessage.Trim(), cancellationToken);
                TempData[response.SuccessFul ? "Success" : "Error"] = response.Message;
            }
            catch (ApiException ex)
            {
                TempData["Error"] = ex.ToUserMessage();
            }
            catch (Exception ex)
            {
                _errorReporter.Report(ex, "مدیریت پیام‌های تماس — ارسال پاسخ", $"id={id}");
                TempData["Error"] = "ارسال پاسخ با خطای غیرمنتظره مواجه شد.";
            }

            return RedirectToAction(nameof(Details), new { id });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<ActionResult> MarkStatus(int id, string status, CancellationToken cancellationToken = default)
        {
            try
            {
                var response = await _client.AdminUpdateContactStatusAsync(id, status, cancellationToken);
                TempData[response.SuccessFul ? "Success" : "Error"] = response.Message;
                if (response.SuccessFul && string.Equals(status, "New", StringComparison.OrdinalIgnoreCase))
                {
                    // Returning to Details would immediately auto-mark the message Read again.
                    return RedirectToAction(nameof(Index));
                }
            }
            catch (ApiException ex)
            {
                TempData["Error"] = ex.ToUserMessage();
            }
            catch (Exception ex)
            {
                _errorReporter.Report(ex, "مدیریت پیام‌های تماس — تغییر وضعیت", $"id={id}, status={status}");
                TempData["Error"] = "تغییر وضعیت پیام با خطا مواجه شد.";
            }

            return RedirectToAction(nameof(Details), new { id });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<ActionResult> Delete(int id, CancellationToken cancellationToken = default)
        {
            try
            {
                var response = await _client.AdminDeleteContactAsync(id, cancellationToken);
                TempData[response.SuccessFul ? "Success" : "Error"] = response.Message;
            }
            catch (ApiException ex)
            {
                TempData["Error"] = ex.ToUserMessage();
            }
            catch (Exception ex)
            {
                _errorReporter.Report(ex, "مدیریت پیام‌های تماس — حذف", $"id={id}");
                TempData["Error"] = "حذف پیام با خطا مواجه شد.";
            }

            return RedirectToAction(nameof(Index));
        }
    }
}
