using Easy_Learn.UI.Services;
using Easy_Learn.UI.Services.Base;
using Easy_Learn.UI.ViewModels.AdminVM;
using Microsoft.AspNetCore.Mvc;
using System.Net.Http.Headers;
using System.Security.Claims;
using System.Text;

namespace Easy_Learn.UI.Areas.Admin.Controllers
{
    [Area("Admin")]
    [Authorize(Policy = PolicyNames.AdminOnly)]
    public class OrderController : Controller
    {
        private readonly IClient _client;
        private readonly IUiErrorReporter _errorReporter;

        public OrderController(IClient client, IUiErrorReporter errorReporter)
        {
            _client = client;
            _errorReporter = errorReporter;
        }

        public async Task<ActionResult> Index(
            int page = 1,
            int pageSize = 10,
            string search = null,
            string status = null,
            DateTime? fromDate = null,
            DateTime? toDate = null)
        {
            _client.HttpClient.DefaultRequestHeaders.Authorization =
                new AuthenticationHeaderValue("Bearer", User.FindFirstValue(ClaimTypes.NameIdentifier));

            PagedVM<AdminOrderListVM> paged;
            try
            {
                paged = await _client.AdminOrdersAsync(page, pageSize, search, status, fromDate, toDate);
            }
            catch (Exception ex)
            {
                _errorReporter.Report(ex, "مدیریت سفارش‌ها — دریافت لیست", $"page={page}, search={search}");
                paged = new PagedVM<AdminOrderListVM>();
                ViewBag.Error = "دریافت لیست سفارش‌ها از سرور با خطا مواجه شد";
            }

            ViewBag.Page = paged.Page;
            ViewBag.PageSize = paged.PageSize;
            ViewBag.TotalCount = paged.TotalCount;
            ViewBag.TotalPages = paged.TotalPages;
            ViewBag.HasPrevious = paged.HasPrevious;
            ViewBag.HasNext = paged.HasNext;
            ViewBag.Search = search ?? "";
            ViewBag.Status = status ?? "";
            ViewBag.FromDate = fromDate?.ToString("yyyy-MM-dd") ?? "";
            ViewBag.ToDate = toDate?.ToString("yyyy-MM-dd") ?? "";

            ViewData["RouteValues"] = new Dictionary<string, string>
            {
                ["pageSize"] = pageSize.ToString(),
                ["search"] = search ?? "",
                ["status"] = status ?? "",
                ["fromDate"] = fromDate?.ToString("yyyy-MM-dd") ?? "",
                ["toDate"] = toDate?.ToString("yyyy-MM-dd") ?? ""
            };

            return View(paged.Items ?? new List<AdminOrderListVM>());
        }

        public async Task<ActionResult> Export(
            string search = null,
            string status = null,
            DateTime? fromDate = null,
            DateTime? toDate = null)
        {
            _client.HttpClient.DefaultRequestHeaders.Authorization =
                new AuthenticationHeaderValue("Bearer", User.FindFirstValue(ClaimTypes.NameIdentifier));

            try
            {
                var csv = await _client.AdminOrdersExportAsync(search, status, fromDate, toDate);
                // BOM so Excel renders Persian text correctly
                var bytes = Encoding.UTF8.GetBytes("\uFEFF" + csv);
                return File(bytes, "text/csv", $"orders-{DateTime.Now:yyyyMMdd-HHmm}.csv");
            }
            catch (Exception ex)
            {
                _errorReporter.Report(ex, "مدیریت سفارش‌ها — خروجی CSV", $"search={search}, status={status}");
                TempData["Error"] = "تولید خروجی CSV با خطا مواجه شد";
                return RedirectToAction(nameof(Index), new { search, status, fromDate, toDate });
            }
        }

        public async Task<ActionResult> Details(int id)
        {            _client.HttpClient.DefaultRequestHeaders.Authorization =
                new AuthenticationHeaderValue("Bearer", User.FindFirstValue(ClaimTypes.NameIdentifier));

            try
            {
                var order = await _client.AdminOrderAsync(id);
                if (order == null)
                {
                    TempData["Error"] = "سفارش مورد نظر یافت نشد";
                    return RedirectToAction(nameof(Index));
                }
                return View(order);
            }
            catch (Exception ex)
            {
                _errorReporter.Report(ex, "مدیریت سفارش‌ها — جزئیات", $"id={id}");
                TempData["Error"] = "دریافت جزئیات سفارش با خطا مواجه شد";
                return RedirectToAction(nameof(Index));
            }
        }
    }
}
