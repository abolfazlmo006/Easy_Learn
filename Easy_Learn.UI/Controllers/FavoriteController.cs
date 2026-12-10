using Microsoft.AspNetCore.Mvc;
using System.Net.Http.Headers;
using System.Security.Claims;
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
            _client.HttpClient.DefaultRequestHeaders.Authorization =
                new AuthenticationHeaderValue("Bearer", User.FindFirstValue(ClaimTypes.NameIdentifier));

            var courseIds = await _client.GetByUser3Async(HttpContext.RequestAborted);
            var courses = new List<CourseListVM>();

            foreach (var id in courseIds)
            {
                if (int.TryParse(id, out int courseId))
                {
                    try
                    {
                        var course = await _client.CourseGETAsync(courseId, HttpContext.RequestAborted);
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
            _client.HttpClient.DefaultRequestHeaders.Authorization =
                new AuthenticationHeaderValue("Bearer", User.FindFirstValue(ClaimTypes.NameIdentifier));

            try
            {
                await _client.FavoritePOSTAsync(courseId, HttpContext.RequestAborted);
            }
            catch (Exception ex)
            {
                _errorReporter.Report(ex, "افزودن/حذف علاقه‌مندی", $"CourseId={courseId}");
            }

            return RedirectToAction("Details", "Home", new { id = courseId });
        }

        public async Task<ActionResult> Remove(int courseId)
        {
            _client.HttpClient.DefaultRequestHeaders.Authorization =
                new AuthenticationHeaderValue("Bearer", User.FindFirstValue(ClaimTypes.NameIdentifier));

            try
            {
                await _client.FavoriteDELETEAsync(courseId, HttpContext.RequestAborted);
            }
            catch (ApiException ex)
            {
                TempData["Error"] = ex.ToUserMessage();
            }
            return RedirectToAction(nameof(Index));
        }
    }
}
