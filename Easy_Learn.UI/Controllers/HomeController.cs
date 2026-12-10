global using AutoMapper;
using Easy_Learn.UI.Helpers;
using Easy_Learn.UI.Models;
using Easy_Learn.UI.Services;
using Easy_Learn.UI.Services.Base;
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

        public async Task<IActionResult> Index()
        {
            try
            {
                var apiresponse = await _client.CourseAllAsync(HttpContext.RequestAborted);
                var map = _mapper.Map<List<CourseListVM>>(apiresponse);
                return View(map);
            }
            catch (Exception ex)
            {
                return this.UiError(_errorReporter, ex, "صفحه اصلی — دریافت دوره‌ها");
            }
        }

        [Route("Details/{Id:int}")]
        public async Task<ActionResult<CourseDetailVM>> Details(int Id)
        {
            try
            {
                var apiresponse = await _client.CourseGETAsync(Id, HttpContext.RequestAborted);
                var map = _mapper.Map<CourseDetailVM>(apiresponse);

                return View(map);
            }
            catch (Exception ex)
            {
                return this.UiError(_errorReporter, ex, "جزئیات دوره", $"id={Id}");
            }
        }

        [Route("Details/{Id:int}/Questions")]
        public async Task<ActionResult> QuestionsCourse(int Id)
        {
            try
            {
                var apiresponse = await _client.GetForCourseAsync(Id, HttpContext.RequestAborted);
                var map = _mapper.Map<List<GetQuestionCourseListVM>>(apiresponse);
                ViewData["Id"] = Id;
                return View(map);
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

            return RedirectToAction(nameof(Index));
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
