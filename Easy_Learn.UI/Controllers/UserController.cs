using Easy_Learn.UI.Helpers;
using Easy_Learn.UI.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;

namespace Easy_Learn.UI.Controllers
{
    [Authorize]
    public class UserController : Controller
    {
        private readonly IClient _client;
        private readonly IMapper _mapper;
        private readonly IUiErrorReporter _errorReporter;
        public UserController(IClient client, IMapper mapper, IUiErrorReporter errorReporter)
        {
            _client = client;
            _mapper = mapper;
            _errorReporter = errorReporter;
        }

        public async Task<ActionResult> Index()
        {
            try
            {
                var apiresponse = await _client.ProfileAsync(HttpContext.RequestAborted);
                var map = _mapper.Map<ProfileUserVM>(apiresponse);
                return View(map);
            }
            catch (Exception ex)
            {
                return this.UiError(_errorReporter, ex, "پروفایل کاربر");
            }
        }

        public ActionResult ChangePassword()
        {
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<ActionResult> ChangePassword(ChangePasswordVM vM)
        {
            if (!ModelState.IsValid)
            {
                return View(vM);
            }

            var map = _mapper.Map<ChangePasswordDto>(vM);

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

            TempData["Success"] = "رمز عبور با موفقیت تغییر کرد";
            return RedirectToAction(nameof(Index));
        }
        public async Task<ActionResult> Edit()
        {
            try
            {
                var apiresponse = await _client.ProfileAsync(HttpContext.RequestAborted);
                var map = _mapper.Map<ProfileUserVM>(apiresponse);

                return View(map);
            }
            catch (Exception ex)
            {
                return this.UiError(_errorReporter, ex, "ویرایش پروفایل — دریافت اطلاعات");
            }
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<ActionResult> Edit(ProfileUserVM vM)
        {
            if (!ModelState.IsValid)
            {
                return View(vM);
            }

            // No update-profile endpoint is currently exposed by the API,
            // so the submitted data is simply accepted and the user is redirected back.
            TempData["Warning"] = "ذخیره‌ی پروفایل در حال حاضر در دسترس نیست؛ تغییری ثبت نشد";
            return RedirectToAction(nameof(Index));
        }

        public async Task<ActionResult> Comments()
        {
            try
            {
                var apiresponse = await _client.GetByUserAsync(HttpContext.RequestAborted);
                var map = _mapper.Map<List<CommentsVM>>(apiresponse);

                return View(map);
            }
            catch (Exception ex)
            {
                return this.UiError(_errorReporter, ex, "دیدگاه‌های کاربر");
            }
        }

        public async Task<ActionResult> Questions()
        {
            try
            {
                var apiresponse = await _client.GetForUser2Async(HttpContext.RequestAborted);
                var apiresponse2 = await _client.GetForUserAsync(HttpContext.RequestAborted);

                var map = _mapper.Map<List<GetQuestionCourseListVM>>(apiresponse);
                var map2 = _mapper.Map<List<GetAnswerQuestionListVM>>(apiresponse2);

                return View(new Answers_QuestionsVM { GetAnswers = map2, GetQuestions = map });
            }
            catch (Exception ex)
            {
                return this.UiError(_errorReporter, ex, "پرسش‌ها و پاسخ‌های کاربر");
            }
        }
        [Route("Noifications")]
        public async Task<ActionResult> Notifications()
        {
            try
            {
                var apiresponse = await _client.GetByUser4Async(HttpContext.RequestAborted);

                var map = _mapper.Map<List<GetNotificationVM>>(apiresponse.OrderByDescending(a => a.Id));

                return View(map);
            }
            catch (Exception ex)
            {
                return this.UiError(_errorReporter, ex, "اعلان‌های کاربر");
            }
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [Route("DeleteAllNotifications")]
        public async Task<ActionResult> DeleteAllNotifications()
        {
            try
            {
                await _client.DeleteAllForUserAsync(HttpContext.RequestAborted);
                TempData["Success"] = "همه‌ی اعلان‌ها حذف شدند";
            }
            catch (Easy_Learn.UI.Services.Base.ApiException ex)
            {
                TempData["Error"] = ex.ToUserMessage();
            }
            return RedirectToAction(nameof(Notifications));
        }
    }
}
