using Easy_Learn.UI.Helpers;
using Easy_Learn.UI.Models;
using Easy_Learn.UI.Services;
using Easy_Learn.UI.Services.Base;
using Easy_Learn.UI.ViewModels.Common;
using Easy_Learn.UI.ViewModels.ContactVM;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Diagnostics;
using System.Security.Claims;

namespace Easy_Learn.UI.Controllers
{
    public class HomeController : Controller
    {
        private readonly ILogger<HomeController> _logger;
        private readonly IMapper _mapper;
        private readonly IClient _client;
        private readonly IUiErrorReporter _errorReporter;
        public HomeController(ILogger<HomeController> logger, IMapper mapper, IClient client, IUiErrorReporter errorReporter)
        {
            _logger = logger;
            _mapper = mapper;
            _client = client;
            _errorReporter = errorReporter;
        }

        public async Task<IActionResult> Index(int page = 1, int pageSize = 20)
        {
            try
            {
                var coursesTask = _client.CourseAllAsync(page, pageSize, HttpContext.RequestAborted);
                var categoriesTask = GetCategoryCountSafeAsync(HttpContext.RequestAborted);
                var freeCoursesTask = GetFreeCourseCountSafeAsync();

                await Task.WhenAll(coursesTask, categoriesTask, freeCoursesTask);

                var apiresponse = await coursesTask;
                var map = _mapper.Map<List<CourseListVM>>(apiresponse.Items);

                ViewData["TotalCourseCount"] = apiresponse.TotalCount;
                ViewData["CategoryCount"] = await categoriesTask;
                ViewData["FreeCourseCount"] = await freeCoursesTask;

                return View(new PagedViewModel<CourseListVM>(map, apiresponse.Page, apiresponse.PageSize, apiresponse.TotalCount));
            }
            catch (Exception ex)
            {
                return this.UiError(_errorReporter, ex, "صفحه اصلی — دریافت دوره‌ها");
            }
        }

        private async Task<int?> GetCategoryCountSafeAsync(CancellationToken cancellationToken)
        {
            try
            {
                var categories = await _client.GetAsync(cancellationToken);
                return categories?.Count;
            }
            catch
            {
                return null;
            }
        }

        private async Task<int?> GetFreeCourseCountSafeAsync()
        {
            try
            {
                var freeCourses = await _client.CourseFilteredAsync(1, 1, null, null, null, "free", null);
                return freeCourses?.TotalCount;
            }
            catch
            {
                return null;
            }
        }

        [Route("Details/{Id:int}")]
        public async Task<ActionResult<CourseDetailVM>> Details(int Id, int page = 1, int pageSize = 10)
        {
            try
            {
                var apiresponse = await _client.CourseGETAsync(Id, page, pageSize, HttpContext.RequestAborted);
                var map = _mapper.Map<CourseDetailVM>(apiresponse);

                if (User?.Identity?.IsAuthenticated == true && map != null)
                {
                    try
                    {
                        var favIds = await _client.GetByUser3Async(HttpContext.RequestAborted);
                        map.IsFavorite = favIds != null && favIds.Contains(Id.ToString());
                    }
                    catch
                    {
                        // Favorite state is best-effort; never block course detail rendering.
                    }
                }

                return View(map);
            }
            catch (Exception ex)
            {
                return this.UiError(_errorReporter, ex, "جزئیات دوره", $"id={Id}");
            }
        }

        [Route("Details/{Id:int}/Questions")]
        public async Task<ActionResult> QuestionsCourse(int Id, int page = 1, int pageSize = 10)
        {
            try
            {
                var apiresponse = await _client.GetForCourseAsync(Id, page, pageSize, HttpContext.RequestAborted);
                var map = _mapper.Map<List<GetQuestionCourseListVM>>(apiresponse.Items);
                ViewData["Id"] = Id;
                return View(new PagedViewModel<GetQuestionCourseListVM>(map, apiresponse.Page, apiresponse.PageSize, apiresponse.TotalCount));
            }
            catch (Exception ex)
            {
                return this.UiError(_errorReporter, ex, "پرسش‌های دوره", $"id={Id}");
            }
        }

        [Authorize]
        public ActionResult RequestTeacher()
        {
            return View();
        }

        [Authorize]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<ActionResult> RequestTeacher(RequestForTeacherVM vM)
        {
            if (!ModelState.IsValid)
            {
                return View(vM);
            }

            var map = _mapper.Map<RequestForTeacherDto>(vM);

            try
            {
                await _client.RequestForTeacherAsync(map, HttpContext.RequestAborted);
            }
            catch (ApiException ex)
            {
                ModelState.AddModelError(string.Empty, ex.ToUserMessage());
                return View(vM);
            }

            return View("RequestTeacherSuccess", new ResultMessageVM
            {
                Title = "درخواست شما ثبت شد",
                Message = "درخواست تدریس شما دریافت شد. تیم مدیریت آن را بررسی می‌کند و نتیجه از طریق ایمیل و اعلان‌های حساب به شما اطلاع داده می‌شود.",
                Icon = "fa-chalkboard-user",
                PrimaryText = "بازگشت به خانه",
                PrimaryUrl = Url.Action("Index", "Home"),
                SecondaryText = "مشاهده دوره‌ها",
                SecondaryUrl = Url.Action("Index", "Course")
            });
        }

        [HttpGet("Contact")]
        public async Task<IActionResult> Contact(CancellationToken cancellationToken = default)
        {
            var vm = new ContactFormVM();

            if (User?.Identity?.IsAuthenticated == true)
            {
                try
                {
                    var profile = await _client.GetUserProfileFullAsync(cancellationToken);
                    if (profile != null)
                    {
                        vm.FullName = profile.Full_Name ?? string.Empty;
                        vm.Email = profile.Email ?? string.Empty;
                    }
                }
                catch
                {
                    // Auto-fill is best-effort; never block rendering the contact page.
                    vm.FullName = User.FindFirstValue(ClaimTypes.GivenName) ?? string.Empty;
                }
            }

            return View(vm);
        }

        [HttpPost("Contact")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Contact(ContactFormVM vm, CancellationToken cancellationToken = default)
        {
            if (!ModelState.IsValid)
            {
                return View(vm);
            }

            try
            {
                await _client.SubmitContactAsync(new ContactSubmitRequestDto
                {
                    FullName = vm.FullName,
                    Email = vm.Email,
                    Phone = vm.Phone,
                    Subject = vm.Subject,
                    Message = vm.Message,
                    Website = vm.Website
                }, cancellationToken);
            }
            catch (ApiException ex)
            {
                ModelState.AddModelError(string.Empty, ex.ToUserMessage());
                return View(vm);
            }

            return View("ContactSuccess", new ResultMessageVM
            {
                Title = "پیام شما ثبت شد",
                Message = "پیام شما با موفقیت دریافت شد. تیم پشتیبانی ایزی‌لرن آن را بررسی می‌کند و در اسرع وقت از طریق ایمیل با شما تماس می‌گیرد.",
                Icon = "fa-envelope-circle-check",
                PrimaryText = "بازگشت به خانه",
                PrimaryUrl = Url.Action("Index", "Home"),
                SecondaryText = "مشاهده دوره‌ها",
                SecondaryUrl = Url.Action("Index", "Course")
            });
        }

        [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
        public IActionResult Error()
        {
            return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
        }

        /// <summary>
        /// Friendly page for an optimistic-concurrency conflict (API answered 409):
        /// the user simply retries instead of seeing the generic error page.
        /// </summary>
        [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
        public IActionResult ConcurrencyConflict()
        {
            Response.StatusCode = StatusCodes.Status409Conflict;
            return View();
        }
    }
}
