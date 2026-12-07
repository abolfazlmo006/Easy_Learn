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
        /// صفحه‌ی دوره‌ها با فیلتر پیشرفته و صفحه‌بندی — همه‌چیز سروری.
        /// /Course و /Course/Category/{id} هر دو اینجا جمع شده‌اند (categoryId اختیاری).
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
            // واکشی موازی دوره‌ها و دسته‌بندی‌ها
            var coursesTask = _client.CourseFilteredAsync(page, pageSize, search, categoryId, level, priceType, sort);
            var categoriesTask = _client.GetAsync();
            await Task.WhenAll(coursesTask, categoriesTask);

            var paged = coursesTask.Result;

            var pageVM = new CourseIndexPageVM
            {
                Courses = paged.Items,
                Categories = _mapper.Map<List<GetCategoryVM>>(categoriesTask.Result),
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

            // عنوان صفحه بر اساس دسته‌بندی انتخابی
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
