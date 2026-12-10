using Easy_Learn.UI.Models;
using Easy_Learn.UI.ViewModels.CategoryVM;
using Microsoft.AspNetCore.Mvc;

namespace Easy_Learn.UI.Controllers
{
    public class CourseController : Controller
    {
        private readonly IClient _client;
        private readonly IMapper _mapper;
        public CourseController(IClient client, IMapper mapper)
        {
            _client = client;
            _mapper = mapper;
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
            // Fetch courses and categories in parallel
            var coursesTask = _client.CourseFilteredAsync(page, pageSize, search, categoryId, level, priceType, sort);
            var categoriesTask = _client.GetAsync(HttpContext.RequestAborted);
            await Task.WhenAll(coursesTask, categoriesTask);

            var paged = await coursesTask;
            var categories = await categoriesTask;

            var pageVM = new CourseIndexPageVM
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

            return View(pageVM);
        }

        [Route("Category/{Id:int}")]
        public ActionResult Category(int Id) => RedirectToAction(nameof(Index), new { categoryId = Id });
    }
}
