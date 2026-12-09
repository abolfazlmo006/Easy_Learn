using Easy_Learn.UI.Services;
using Easy_Learn.UI.Services.Base;
using Easy_Learn.UI.ViewModels.AdminVM;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using System.Net.Http.Headers;
using System.Security.Claims;

namespace Easy_Learn.UI.Areas.Admin.Controllers
{
    [Area("Admin")]
    [Authorize(Policy = PolicyNames.AdminOnly)]
    public class HomeController : Controller
    {
        private readonly IClient _client;
        private readonly IMapper _mapper;
        public HomeController(IClient clinet, IMapper mapper)
        {
            _client = clinet;
            _mapper = mapper;
        }

        // GET: HomeController
        public async Task<ActionResult> Index()
        {
            _client.HttpClient.DefaultRequestHeaders.Authorization =
                new AuthenticationHeaderValue("Bearer", User.FindFirstValue(ClaimTypes.NameIdentifier));

            var dashboard = new AdminDashboardVM();
            try
            {
                dashboard = await _client.AdminDashboardAsync();
            }
            catch (Exception)
            {
                ViewBag.Error = "دریافت آمار داشبورد از سرور با خطا مواجه شد";
            }

            var courses = new List<CourseDetailVM>();
            try
            {
                var apiresponse = await _client.GetByAdmin2Async();
                courses = _mapper.Map<List<CourseDetailVM>>(apiresponse);
            }
            catch (Exception)
            {
                ViewBag.CourseError = "دریافت لیست دوره‌ها از سرور با خطا مواجه شد";
            }

            return View(new AdminHomeVM { Dashboard = dashboard, Courses = courses });
        }

        public async Task<ActionResult> Requests()
        {
            _client.HttpClient.DefaultRequestHeaders.Authorization =
                new AuthenticationHeaderValue("Bearer", User.FindFirstValue(ClaimTypes.NameIdentifier));
            var apiresponse = await _client.GetRequestForTeacherAsync();
            var map = _mapper.Map<List<GetRequestForTeacherVM>>(apiresponse);

            return View(map);   
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<ActionResult> VerifyRequestTeacher(int Id)
        {
            _client.HttpClient.DefaultRequestHeaders.Authorization =
                new AuthenticationHeaderValue("Bearer", User.FindFirstValue(ClaimTypes.NameIdentifier));
            try
            {
                await _client.VerifyRequestForTeacherAsync(Id);
                TempData["Success"] = "درخواست تدریس تایید شد";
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
            _client.HttpClient.DefaultRequestHeaders.Authorization =
                new AuthenticationHeaderValue("Bearer", User.FindFirstValue(ClaimTypes.NameIdentifier));

            if (string.IsNullOrWhiteSpace(reason) || reason.Trim().Length < 5)
            {
                TempData["Error"] = "دلیل رد باید حداقل ۵ نویسه باشد";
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
