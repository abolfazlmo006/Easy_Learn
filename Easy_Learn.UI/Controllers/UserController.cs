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
            var apiresponse = await _client.ProfileAsync();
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
                await _client.ChangePasswordAsync(map);
            }
            catch (Easy_Learn.UI.Services.Base.ApiException ex) when (ex.StatusCode == 409)
            {
                // The profile was modified elsewhere in the meantime; the validation
                // summary on the view shows this instead of the generic error page.
                ModelState.AddModelError(string.Empty,
                    "اطلاعات حساب شما توسط کاربر دیگری تغییر کرده است؛ لطفاً صفحه را دوباره بارگذاری کرده و مجدداً تلاش کنید");
                return View(vM);
            }

            return RedirectToAction(nameof(Index));
        }
        public async Task<ActionResult> Edit()
        {
            _client.HttpClient.DefaultRequestHeaders.Authorization =
                    new AuthenticationHeaderValue("Bearer", User.FindFirstValue(ClaimTypes.NameIdentifier));

            var apiresponse = await _client.ProfileAsync();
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

            var apiresponse = await _client.GetByUserAsync();
            var map = _mapper.Map<List<CommentsVM>>(apiresponse);

            return View(map);
        }

        public async Task<ActionResult> Questions()
        {
            _client.HttpClient.DefaultRequestHeaders.Authorization =
                    new AuthenticationHeaderValue("Bearer", User.FindFirstValue(ClaimTypes.NameIdentifier));

            var apiresponse = await _client.GetForUser2Async();
            var apiresponse2 = await _client.GetForUserAsync();

            var map = _mapper.Map<List<GetQuestionCourseListVM>>(apiresponse);
            var map2 = _mapper.Map<List<GetAnswerQuestionListVM>>(apiresponse2);

            return View(new Answers_QuestionsVM { GetAnswers = map2, GetQuestions = map });
        }
        [Route("Noifications")]
        public async Task<ActionResult> Notifications()
        {
            _client.HttpClient.DefaultRequestHeaders.Authorization =
                    new AuthenticationHeaderValue("Bearer", User.FindFirstValue(ClaimTypes.NameIdentifier));

            var apiresponse = await _client.GetByUser4Async();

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

            await _client.DeleteAllForUserAsync();
            return RedirectToAction(nameof(Notifications));
        }
    }
}
