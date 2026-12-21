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
            ICollection<string> courseIds;
            try
            {
                courseIds = await _client.GetByUser3Async(HttpContext.RequestAborted);
            }
            catch (Exception ex)
            {
                return this.UiError(_errorReporter, ex, "لیست علاقه‌مندی‌ها — دریافت شناسه‌ها");
            }

            var courses = new List<CourseListVM>();

            foreach (var id in courseIds)
            {
                if (int.TryParse(id, out int courseId))
                {
                    try
                    {
                        var course = await _client.CourseGETAsync(courseId, 1, 20, HttpContext.RequestAborted);
                        courses.Add(new CourseListVM
                        {
                            Id = course.Id,
                            Name = course.Name,
                            ShortDescription = course.ShortDescription,
                            Image = course.Image,
                            Price = course.Price,
                            IsFree = course.IsFree
                        });
                    }
                    catch (Exception ex)
                    {
                        // Invalid/deleted course - skip the record but keep it logged
                        _errorReporter.Report(ex, "خواندن لیست علاقه‌مندی‌ها", $"CourseId={courseId}");
                    }
                }
            }

            return View(courses);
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
