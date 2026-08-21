using Microsoft.AspNetCore.Mvc;
using System.Net.Http.Headers;
using System.Security.Claims;

namespace Easy_Learn.UI.Controllers
{
    [Authorize]
    public class FavoriteController : Controller
    {
        private readonly IClient _client;
        private readonly IMapper _mapper;
        public FavoriteController(IClient client, IMapper mapper)
        {
            _client = client;
            _mapper = mapper;
        }

        public async Task<ActionResult> Index()
        {
            _client.HttpClient.DefaultRequestHeaders.Authorization =
                new AuthenticationHeaderValue("Bearer", User.FindFirstValue(ClaimTypes.NameIdentifier));

            var courseIds = await _client.GetByUser3Async();
            var courses = new List<CourseListVM>();

            foreach (var id in courseIds)
            {
                if (int.TryParse(id, out int courseId))
                {
                    try
                    {
                        var course = await _client.CourseGETAsync(courseId);
                        courses.Add(new CourseListVM
                        {
                            Id = course.Id,
                            Name = course.Name,
                            Short_Description = course.Short_Description,
                            Image = course.Image,
                            Price = course.Price,
                            IsFree = course.IsFree
                        });
                    }
                    catch { /* skip invalid course ids */ }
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
                await _client.FavoritePOSTAsync(courseId);
            }
            catch { /* ignore errors */ }

            return RedirectToAction("Details", "Home", new { id = courseId });
        }

        public async Task<ActionResult> Remove(int courseId)
        {
            _client.HttpClient.DefaultRequestHeaders.Authorization =
                new AuthenticationHeaderValue("Bearer", User.FindFirstValue(ClaimTypes.NameIdentifier));

            await _client.FavoriteDELETEAsync(courseId);
            return RedirectToAction(nameof(Index));
        }
    }
}
