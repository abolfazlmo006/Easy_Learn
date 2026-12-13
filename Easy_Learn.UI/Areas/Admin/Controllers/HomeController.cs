using Easy_Learn.UI.Helpers;
using Easy_Learn.UI.Services;
using Easy_Learn.UI.Services.Base;
using Easy_Learn.UI.ViewModels.AdminVM;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;

namespace Easy_Learn.UI.Areas.Admin.Controllers
{
    [Area("Admin")]
    [Authorize(Policy = PolicyNames.AdminOnly)]
    public class HomeController : Controller
    {
        private readonly IClient _client;
        private readonly IMapper _mapper;
        private readonly IUiErrorReporter _errorReporter;
        public HomeController(IClient clinet, IMapper mapper, IUiErrorReporter errorReporter)
        {
            _client = clinet;
            _mapper = mapper;
            _errorReporter = errorReporter;
        }

        // GET: HomeController
        public async Task<ActionResult> Index()
        {
            // The two calls are independent: start both, then wait once. Each
            // helper catches its own exception so one failure cannot hide the
            // other panel's result.
            var dashboardTask = FetchDashboardAsync();
            var coursesTask = FetchCoursesAsync();

            await Task.WhenAll(dashboardTask, coursesTask);

            var dashboard = await dashboardTask;
            var courses = await coursesTask;

            if (dashboard.Error is { } dashboardError)
            {
                _errorReporter.Report(dashboardError, "داشبورد مدیر — دریافت آمار");
                ViewBag.Error = "دریافت آمار داشبورد از سرور با خطا مواجه شد";
            }

            if (courses.Error is { } coursesError)
            {
                _errorReporter.Report(coursesError, "داشبورد مدیر — دریافت دوره‌ها");
                ViewBag.CourseError = "دریافت لیست دوره‌ها از سرور با خطا مواجه شد";
            }

            return View(new AdminHomeVM
            {
                Dashboard = dashboard.Value ?? new AdminDashboardVM(),
                Courses = courses.Value ?? new List<CourseDetailVM>()
            });
        }

        private async Task<(AdminDashboardVM? Value, Exception? Error)> FetchDashboardAsync()
        {
            try
            {
                return (await _client.AdminDashboardAsync(), null);
            }
            catch (Exception ex)
            {
                return (null, ex);
            }
        }

        private async Task<(List<CourseDetailVM>? Value, Exception? Error)> FetchCoursesAsync()
        {
            try
            {
                var apiresponse = await _client.GetByAdmin2Async(HttpContext.RequestAborted);
                return (_mapper.Map<List<CourseDetailVM>>(apiresponse), null);
            }
            catch (Exception ex)
            {
                return (null, ex);
            }
        }

        public async Task<ActionResult> Requests()
        {
            try
            {
                var apiresponse = await _client.GetRequestForTeacherAsync(HttpContext.RequestAborted);
                var map = _mapper.Map<List<GetRequestForTeacherVM>>(apiresponse);

                return View(map);
            }
            catch (Exception ex)
            {
                return this.UiError(_errorReporter, ex, "درخواست‌های تدریس — دریافت لیست");
            }
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<ActionResult> VerifyRequestTeacher(int Id)
        {
            try
            {
                await _client.VerifyRequestForTeacherAsync(Id, HttpContext.RequestAborted);
                TempData["Success"] = "درخواست تدریس تأیید شد";
            }
            catch (ApiException ex)
            {
                TempData["Error"] = ex.ToUserMessage();
            }
            return RedirectToAction("Requests");
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<ActionResult> RejectRequestTeacher(int Id, string reason)
        {
            if (string.IsNullOrWhiteSpace(reason) || reason.Trim().Length < 5)
            {
                TempData["Error"] = "دلیل رد باید حداقل ۵ نویسه داشته باشد";
                return RedirectToAction("Requests");
            }

            try
            {
                var response = await _client.RejectRequestForTeacherAsync(Id, reason.Trim());
                TempData[response.SuccessFul ? "Success" : "Error"] = response.Message;
            }
            catch (ApiException ex)
            {
                TempData["Error"] = ex.ToUserMessage();
            }
            return RedirectToAction("Requests");
        }

    }
}
