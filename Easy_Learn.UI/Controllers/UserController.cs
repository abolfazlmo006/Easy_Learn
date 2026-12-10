using Easy_Learn.UI.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Net.Http.Headers;
using System.Security.Claims;

namespace Easy_Learn.UI.Controllers
{
    [Authorize]
    public class UserController : Controller
    {
        private readonly IClient _client;
        private readonly IMapper _mapper;
        public UserController(IClient client, IMapper mapper)
        {
            _client = client;
            _mapper = mapper;
        }

        public async Task<ActionResult> Index()
        {
            _client.HttpClient.DefaultRequestHeaders.Authorization =
                    new AuthenticationHeaderValue("Bearer", User.FindFirstValue(ClaimTypes.NameIdentifier));
            var apiresponse = await _client.ProfileAsync(HttpContext.RequestAborted);
            var map = _mapper.Map<ProfileUserVM>(apiresponse);
            return View(map);
        }

        public ActionResult ChangePassword()
        {
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<ActionResult> ChangePassword(ChangePasswordVM vM)
        {
            var map = _mapper.Map<ChangePasswordDto>(vM);

            _client.HttpClient.DefaultRequestHeaders.Authorization =
                    new AuthenticationHeaderValue("Bearer", User.FindFirstValue(ClaimTypes.NameIdentifier));

            try
            {
                var response = await _client.ChangePasswordAsync(map, HttpContext.RequestAborted);
                if (!response.SuccessFul)
                {
                    ModelState.AddModelError(string.Empty, response.Message ?? "تغییر رمز عبور با خطا مواجه شد");
                    return View(vM);
                }
            }
            catch (Easy_Learn.UI.Services.Base.ApiException ex)
            {
                // The API answers 409 for a stale write and 422 for wrong/weak
                // passwords; the validation summary on the view shows the message.
                ModelState.AddModelError(string.Empty, ex.ToUserMessage());
                return View(vM);
            }

            return RedirectToAction(nameof(Index));
        }
        public async Task<ActionResult> Edit()
        {
            _client.HttpClient.DefaultRequestHeaders.Authorization =
                    new AuthenticationHeaderValue("Bearer", User.FindFirstValue(ClaimTypes.NameIdentifier));

            var apiresponse = await _client.ProfileAsync(HttpContext.RequestAborted);
            var map = _mapper.Map<ProfileUserVM>(apiresponse);

            return View(map);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<ActionResult> Edit(ProfileUserVM vM)
        {
            _client.HttpClient.DefaultRequestHeaders.Authorization =
                    new AuthenticationHeaderValue("Bearer", User.FindFirstValue(ClaimTypes.NameIdentifier));

            if (!ModelState.IsValid)
            {
                return View(vM);
            }

            // No update-profile endpoint is currently exposed by the API,
            // so the submitted data is simply accepted and the user is redirected back.
            return RedirectToAction(nameof(Index));
        }

        public async Task<ActionResult> Comments()
        {
            _client.HttpClient.DefaultRequestHeaders.Authorization =
                    new AuthenticationHeaderValue("Bearer", User.FindFirstValue(ClaimTypes.NameIdentifier));

            var apiresponse = await _client.GetByUserAsync(HttpContext.RequestAborted);
            var map = _mapper.Map<List<CommentsVM>>(apiresponse);

            return View(map);
        }

        public async Task<ActionResult> Questions()
        {
            _client.HttpClient.DefaultRequestHeaders.Authorization =
                    new AuthenticationHeaderValue("Bearer", User.FindFirstValue(ClaimTypes.NameIdentifier));

            var apiresponse = await _client.GetForUser2Async(HttpContext.RequestAborted);
            var apiresponse2 = await _client.GetForUserAsync(HttpContext.RequestAborted);

            var map = _mapper.Map<List<GetQuestionCourseListVM>>(apiresponse);
            var map2 = _mapper.Map<List<GetAnswerQuestionListVM>>(apiresponse2);

            return View(new Answers_QuestionsVM { GetAnswers = map2, GetQuestions = map });
        }
        [Route("Noifications")]
        public async Task<ActionResult> Notifications()
        {
            _client.HttpClient.DefaultRequestHeaders.Authorization =
                    new AuthenticationHeaderValue("Bearer", User.FindFirstValue(ClaimTypes.NameIdentifier));

            var apiresponse = await _client.GetByUser4Async(HttpContext.RequestAborted);

            var map = _mapper.Map<List<GetNotificationVM>>(apiresponse.OrderByDescending(a=> a.Id));

            return View(map);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [Route("DeleteAllNotifications")]
        public async Task<ActionResult> DeleteAllNotifications()
        {
            _client.HttpClient.DefaultRequestHeaders.Authorization =
                    new AuthenticationHeaderValue("Bearer", User.FindFirstValue(ClaimTypes.NameIdentifier));

            try
            {
                await _client.DeleteAllForUserAsync(HttpContext.RequestAborted);
            }
            catch (Easy_Learn.UI.Services.Base.ApiException ex)
            {
                TempData["Error"] = ex.ToUserMessage();
            }
            return RedirectToAction(nameof(Notifications));
        }
    }
}
