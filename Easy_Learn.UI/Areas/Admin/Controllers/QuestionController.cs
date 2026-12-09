using Easy_Learn.UI.Services;
using Easy_Learn.UI.Services.Base;
using Easy_Learn.UI.ViewModels.AdminVM;
using Microsoft.AspNetCore.Mvc;
using System.Net.Http.Headers;
using System.Security.Claims;

namespace Easy_Learn.UI.Areas.Admin.Controllers
{
    [Area("Admin")]
    [Authorize(Policy = PolicyNames.AdminOnly)]
    public class QuestionController : Controller
    {
        private readonly IClient _client;
        private readonly IUiErrorReporter _errorReporter;

        public QuestionController(IClient client, IUiErrorReporter errorReporter)
        {
            _client = client;
            _errorReporter = errorReporter;
        }

        public async Task<ActionResult> Index(int page = 1, int pageSize = 10, string search = null)
        {
            _client.HttpClient.DefaultRequestHeaders.Authorization =
                new AuthenticationHeaderValue("Bearer", User.FindFirstValue(ClaimTypes.NameIdentifier));

            PagedVM<AdminQuestionListVM> paged;
            try
            {
                paged = await _client.AdminQuestionsAsync(page, pageSize, search);
            }
            catch (Exception ex)
            {
                _errorReporter.Report(ex, "مدیریت پرسش‌ها — دریافت لیست", $"page={page}, search={search}");
                paged = new PagedVM<AdminQuestionListVM>();
                ViewBag.Error = "دریافت لیست پرسش‌ها از سرور با خطا مواجه شد";
            }

            ViewBag.Page = paged.Page;
            ViewBag.PageSize = paged.PageSize;
            ViewBag.TotalCount = paged.TotalCount;
            ViewBag.TotalPages = paged.TotalPages;
            ViewBag.HasPrevious = paged.HasPrevious;
            ViewBag.HasNext = paged.HasNext;
            ViewBag.Search = search ?? "";

            ViewData["RouteValues"] = new Dictionary<string, string>
            {
                ["pageSize"] = pageSize.ToString(),
                ["search"] = search ?? ""
            };

            return View(paged.Items ?? new List<AdminQuestionListVM>());
        }

        public async Task<ActionResult> Details(int id)
        {
            _client.HttpClient.DefaultRequestHeaders.Authorization =
                new AuthenticationHeaderValue("Bearer", User.FindFirstValue(ClaimTypes.NameIdentifier));

            try
            {
                var question = await _client.AdminQuestionDetailAsync(id);
                if (question == null)
                {
                    TempData["Error"] = "پرسش مورد نظر یافت نشد";
                    return RedirectToAction(nameof(Index));
                }
                return View(question);
            }
            catch (Exception ex)
            {
                _errorReporter.Report(ex, "مدیریت پرسش‌ها — جزئیات", $"id={id}");
                TempData["Error"] = "دریافت جزئیات پرسش با خطا مواجه شد";
                return RedirectToAction(nameof(Index));
            }
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<ActionResult> DeleteQuestion(int id)
        {
            _client.HttpClient.DefaultRequestHeaders.Authorization =
                new AuthenticationHeaderValue("Bearer", User.FindFirstValue(ClaimTypes.NameIdentifier));

            try
            {
                var response = await _client.AdminDeleteQuestionAsync(id);
                TempData[response.SuccessFul ? "Success" : "Error"] = response.Message;
            }
            catch (ApiException ex)
            {
                TempData["Error"] = ex.ToUserMessage();
            }
            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<ActionResult> DeleteAnswer(int id, int questionId)
        {
            _client.HttpClient.DefaultRequestHeaders.Authorization =
                new AuthenticationHeaderValue("Bearer", User.FindFirstValue(ClaimTypes.NameIdentifier));

            try
            {
                var response = await _client.AdminDeleteAnswerAsync(id);
                TempData[response.SuccessFul ? "Success" : "Error"] = response.Message;
            }
            catch (ApiException ex)
            {
                TempData["Error"] = ex.ToUserMessage();
            }
            return RedirectToAction(nameof(Details), new { id = questionId });
        }
    }
}
