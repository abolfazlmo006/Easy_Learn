using Easy_Learn.UI.Helpers;
using Easy_Learn.UI.Models;
using Easy_Learn.UI.Services;
using Easy_Learn.UI.ViewModels.CategoryVM;
using Microsoft.AspNetCore.Mvc;

namespace Easy_Learn.UI.Controllers
{
    public class CourseController : Controller
    {
        private readonly IClient _client;
        private readonly IMapper _mapper;
        private readonly IUiErrorReporter _errorReporter;
        public CourseController(IClient client, IMapper mapper, IUiErrorReporter errorReporter)
        {
            _client = client;
            _mapper = mapper;
            _errorReporter = errorReporter;
        }

        /// <summary>
        /// Courses page with advanced filters and paging - everything server-side.
        /// /Course and /Course/Category/{id} are both handled here (categoryId optional).
        /// </summary>
        public async Task<ActionResult> Index(
            int page = 1,
            int pageSize = 8,
            string search = null,
            int? categoryId = null,
            string level = null,
            string priceType = null,
            string sort = null)
        {
            CourseIndexPageVM pageVM;
            try
            {
                // Fetch courses and categories in parallel
                var coursesTask = _client.CourseFilteredAsync(page, pageSize, search, categoryId, level, priceType, sort);
                var categoriesTask = _client.GetAsync(HttpContext.RequestAborted);
                await Task.WhenAll(coursesTask, categoriesTask);

                var paged = await coursesTask;
                var categories = await categoriesTask;

                pageVM = new CourseIndexPageVM
                {
                    Courses = paged.Items,
                    Categories = _mapper.Map<List<GetCategoryVM>>(categories),
                    Page = paged.Page,
                    PageSize = paged.PageSize,
                    TotalCount = paged.TotalCount,
                    TotalPages = paged.TotalPages,
                    HasPrevious = paged.HasPrevious,
                    HasNext = paged.HasNext,
                    Search = search,
                    CategoryId = categoryId,
                    Level = level,
                    PriceType = priceType,
                    Sort = sort
                };
            }
            catch (Exception ex)
            {
                return this.UiError(_errorReporter, ex, "فهرست دوره‌ها", $"page={page}, search={search}");
            }

            // Page title based on the selected category
            if (categoryId.HasValue && categoryId.Value > 0)
            {
                var cat = pageVM.Categories.FirstOrDefault(c => c.Id == categoryId.Value);
                ViewData["Title"] = cat != null ? $"دوره‌های {cat.Title}" : "دوره‌های آموزشی";
            }
            else
            {
                ViewData["Title"] = "دوره‌های آموزشی برنامه‌نویسی";
            }
            ViewData["MetaDescription"] = "لیست دوره‌های آموزشی برنامه‌نویسی ایزی لرن با فیلتر پیشرفته: جستجو، دسته‌بندی، سطح، قیمت و مرتب‌سازی.";

            if (string.Equals(Request.Headers["X-Requested-With"], "fetch", StringComparison.OrdinalIgnoreCase))
            {
                Response.Headers["X-Course-TotalCount"] = pageVM.TotalCount.ToString();
                Response.Headers["X-Course-Title"] = Uri.EscapeDataString(ViewData["Title"]?.ToString() ?? "دوره‌های آموزشی");
                return PartialView("_CourseCatalogResults", pageVM);
            }

            return View(pageVM);
        }

        [HttpGet]
        [Route("Course/QuickSearch")]
        public async Task<IActionResult> QuickSearch(string? q)
        {
            var term = q?.Trim();
            if (string.IsNullOrEmpty(term) || term.Length < 2)
            {
                return Json(new { total = 0, items = Array.Empty<object>() });
            }

            try
            {
                var paged = await _client.CourseFilteredAsync(1, 5, term, null, null, null, null);
                var items = paged.Items
                    .Where(c => c.IsSuccess)
                    .Select(c => new
                    {
                        id = c.Id,
                        name = c.Name,
                        teacher = c.Teacher_Name,
                        price = c.Price,
                        isFree = c.IsFree,
                        image = c.Image,
                        url = Url.Action("Details", "Home", new { id = c.Id })
                    });
                return Json(new { total = paged.TotalCount, items });
            }
            catch (Exception ex)
            {
                _errorReporter.Report(ex, "جستجوی سریع دوره‌ها", $"q={term}");
                return StatusCode(StatusCodes.Status500InternalServerError, new { error = "خطا در جستجوی دوره‌ها" });
            }
        }

        [Route("Category/{Id:int}")]
        public ActionResult Category(int Id) => RedirectToAction(nameof(Index), new { categoryId = Id });
    }
}
