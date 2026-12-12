using Easy_Learn.UI.Services;
using Easy_Learn.UI.ViewModels;
using Easy_Learn.UI.ViewModels.Common;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;

namespace Easy_Learn.UI.Areas.Admin.Controllers
{
    [Area("Admin")]
    [Authorize(Policy = PolicyNames.AdminOnly)]
    public class AuditController : Controller
    {
        private readonly IAuditApiClient _auditApiClient;
        private readonly IUiErrorReporter _errorReporter;

        public AuditController(IAuditApiClient auditApiClient, IUiErrorReporter errorReporter)
        {
            _auditApiClient = auditApiClient;
            _errorReporter = errorReporter;
        }

        // GET: Admin/Audit - action and error report with filters and paging
        public async Task<ActionResult> Index(
            int page = 1,
            int pageSize = 20,
            string type = null,
            string user = null,
            int range = 0,
            string q = null)
        {
            PagedVM<AuditLogVM> paged;
            try
            {
                paged = await _auditApiClient.GetLogsAsync(page, pageSize, type, user, range, q);
            }
            catch (Exception ex)
            {
                _errorReporter.Report(ex, "گزارش عملیات — دریافت لاگ‌ها", $"page={page}, type={type}");
                paged = new PagedVM<AuditLogVM>();
                ViewBag.Error = "دریافت گزارش از سرور با خطا مواجه شد";
            }

            ViewBag.Type = type;
            ViewBag.User = user;
            ViewBag.Range = range;
            ViewBag.Q = q;
            return View(new PagedViewModel<AuditLogVM>(paged.Items, paged.Page, paged.PageSize, paged.TotalCount));
        }

        // GET: Admin/Audit/Export - filtered logs as CSV
        public async Task<ActionResult> Export(string type = null, string user = null, int range = 0, string q = null)
        {
            try
            {
                var csv = await _auditApiClient.ExportLogsAsync(type, user, range, q);
                // BOM so Excel renders Persian text correctly
                var bytes = System.Text.Encoding.UTF8.GetBytes("\uFEFF" + csv);
                return File(bytes, "text/csv", $"audit-{DateTime.Now:yyyyMMdd-HHmm}.csv");
            }
            catch (Exception ex)
            {
                _errorReporter.Report(ex, "گزارش عملیات — خروجی CSV", $"type={type}, range={range}");
                TempData["Error"] = "تولید خروجی CSV با خطا مواجه شد";
                return RedirectToAction(nameof(Index), new { type, user, range, q });
            }
        }

        // GET: Admin/Audit/Details/5 - full details of an error (stack trace / curl)
        public async Task<ActionResult> Details(long id)
        {
            AuditLogVM log;
            try
            {
                log = await _auditApiClient.GetLogByIdAsync(id);
            }
            catch (Exception ex)
            {
                _errorReporter.Report(ex, "گزارش عملیات — جزئیات", $"id={id}");
                ViewBag.Error = "دریافت جزییات از سرور با خطا مواجه شد";
                return View("Index", new PagedViewModel<AuditLogVM>());
            }

            if (log == null) return NotFound();
            return View(log);
        }
    }
}
