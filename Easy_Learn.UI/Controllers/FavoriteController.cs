using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;
using Easy_Learn.UI.Helpers;
using Easy_Learn.UI.Services;

namespace Easy_Learn.UI.Controllers
{
    [Authorize]
    public class FavoriteController : Controller
    {
        private readonly IClient _client;
        private readonly IMapper _mapper;
        private readonly IUiErrorReporter _errorReporter;
        public FavoriteController(IClient client, IMapper mapper, IUiErrorReporter errorReporter)
        {
            _client = client;
            _mapper = mapper;
            _errorReporter = errorReporter;
        }

        public async Task<ActionResult> Index()
        {
            try
            {
                var courses = await _client.GetFavoriteCoursesAsync(HttpContext.RequestAborted)
                    ?? new List<CourseListVM>();
                return View(courses);
            }
            catch (Exception ex)
            {
                return this.UiError(_errorReporter, ex, "لیست علاقه‌مندی‌ها");
            }
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<ActionResult> Toggle(int courseId)
        {
            var wantsJson = string.Equals(Request.Headers["X-Requested-With"], "fetch", StringComparison.OrdinalIgnoreCase)
                || (Request.Headers.Accept.ToString().Contains("application/json", StringComparison.OrdinalIgnoreCase));

            try
            {
                var response = await _client.FavoritePOSTAsync(courseId, HttpContext.RequestAborted);
                var message = response.SuccessFul
                    ? "وضعیت علاقه‌مندی به‌روزرسانی شد"
                    : (string.IsNullOrWhiteSpace(response.Message) ? "به‌روزرسانی علاقه‌مندی‌ها با خطا مواجه شد" : response.Message);

                if (wantsJson)
                {
                    return response.SuccessFul
                        ? Json(new { success = true, message })
                        : StatusCode(StatusCodes.Status400BadRequest, new { success = false, message });
                }

                TempData[response.SuccessFul ? "Success" : "Error"] = message;
            }
            catch (Exception ex)
            {
                _errorReporter.Report(ex, "افزودن/حذف علاقه‌مندی", $"CourseId={courseId}");
                var errMsg = ex is ApiException api
                    ? api.ToUserMessage()
                    : "به‌روزرسانی علاقه‌مندی‌ها با خطا مواجه شد";

                if (wantsJson)
                {
                    return StatusCode(StatusCodes.Status500InternalServerError, new { success = false, message = errMsg });
                }

                TempData["Error"] = errMsg;
            }

            return RedirectToAction("Details", "Home", new { id = courseId });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<ActionResult> Remove(int courseId)
        {
            try
            {
                await _client.FavoriteDELETEAsync(courseId, HttpContext.RequestAborted);
                TempData["Success"] = "دوره از علاقه‌مندی‌ها حذف شد";
            }
            catch (ApiException ex)
            {
                TempData["Error"] = ex.ToUserMessage();
            }
            return RedirectToAction(nameof(Index));
        }
    }
}
