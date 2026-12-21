using Easy_Learn.UI.Helpers;
using Easy_Learn.UI.Services;
using Easy_Learn.UI.Services.FileUpload;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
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
        private readonly FileUploadService _fileUploadService;
        private readonly INotificationBadgeService _notificationBadgeService;

        public UserController(
            IClient client,
            IMapper mapper,
            IUiErrorReporter errorReporter,
            FileUploadService fileUploadService,
            INotificationBadgeService notificationBadgeService)
        {
            _client = client;
            _mapper = mapper;
            _errorReporter = errorReporter;
            _fileUploadService = fileUploadService;
            _notificationBadgeService = notificationBadgeService;
        }

        public async Task<ActionResult> Index()
        {
            try
            {
                var apiresponse = await _client.GetUserProfileFullAsync(HttpContext.RequestAborted);
                var map = _mapper.Map<ProfileUserVM>(apiresponse) ?? new ProfileUserVM();
                map.courses ??= new List<CourseListVM>();
                map.questions ??= new List<GetQuestionCourseListVM>();
                map.answers ??= new List<GetAnswerQuestionListVM>();
                map.comments ??= new List<CommentsVM>();
                map.RecentNotifications ??= new List<GetNotificationVM>();
                return View(map);
            }
            catch (Exception ex)
            {
                return this.UiError(_errorReporter, ex, "پروفایل کاربر");
            }
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<ActionResult> UploadAvatar(IFormFile? avatarFile)
        {
            var upload = await _fileUploadService.SaveAvatarAsync(avatarFile, HttpContext.RequestAborted);
            if (!upload.Success || string.IsNullOrWhiteSpace(upload.FileName))
            {
                TempData["Error"] = upload.ErrorMessage ?? "آپلود تصویر پروفایل با خطا مواجه شد";
                return RedirectToAction(nameof(Index));
            }

            var newAvatar = upload.FileName;
            try
            {
                var current = await _client.GetUserProfileFullAsync(HttpContext.RequestAborted);
                var oldAvatar = current?.Avatar;

                var response = await _client.UpdateUserProfileAsync(
                    new UpdateProfileRequestDto
                    {
                        Full_Name = current?.Full_Name ?? string.Empty,
                        Age = current?.Age ?? 0,
                        Avatar = newAvatar
                    },
                    HttpContext.RequestAborted);

                if (!response.SuccessFul)
                {
                    _fileUploadService.DeleteAvatar(newAvatar);
                    TempData["Error"] = response.Message ?? "ذخیره تصویر پروفایل با خطا مواجه شد";
                    return RedirectToAction(nameof(Index));
                }

                if (!string.IsNullOrWhiteSpace(oldAvatar) &&
                    !string.Equals(oldAvatar, newAvatar, StringComparison.Ordinal))
                {
                    _fileUploadService.DeleteAvatar(oldAvatar);
                }

                TempData["Success"] = "تصویر پروفایل با موفقیت به‌روزرسانی شد";
            }
            catch (Easy_Learn.UI.Services.Base.ApiException ex)
            {
                _fileUploadService.DeleteAvatar(newAvatar);
                TempData["Error"] = ex.ToUserMessage();
            }
            catch (Exception)
            {
                _fileUploadService.DeleteAvatar(newAvatar);
                TempData["Error"] = "خطا در ذخیره تصویر پروفایل";
            }

            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> MarkNotificationRead(int id, string? returnUrl = null)
        {
            var isAjax = IsAjaxRequest();
            try
            {
                await _client.MarkNotificationReadAsync(id, HttpContext.RequestAborted);
                _notificationBadgeService.Invalidate(User);

                if (isAjax)
                {
                    return Json(new { success = true, id });
                }

                TempData["Success"] = "اعلان به عنوان خوانده‌شده علامت‌گذاری شد";
                return RedirectToLocalOrAction(returnUrl, nameof(Notifications));
            }
            catch (Easy_Learn.UI.Services.Base.ApiException ex)
            {
                if (isAjax)
                {
                    var statusCode = ex.StatusCode is >= 400 and <= 599 ? ex.StatusCode : StatusCodes.Status400BadRequest;
                    return StatusCode(statusCode, new { success = false, message = ex.ToUserMessage() });
                }

                TempData["Error"] = ex.ToUserMessage();
                return RedirectToLocalOrAction(returnUrl, nameof(Notifications));
            }
        }

        private IActionResult RedirectToLocalOrAction(string? returnUrl, string fallbackAction)
        {
            if (!string.IsNullOrWhiteSpace(returnUrl) && Url != null && Url.IsLocalUrl(returnUrl))
            {
                return LocalRedirect(returnUrl);
            }

            return RedirectToAction(fallbackAction);
        }

        private bool IsAjaxRequest()
        {
            var requestedWith = Request.Headers["X-Requested-With"].ToString();
            if (string.Equals(requestedWith, "fetch", StringComparison.OrdinalIgnoreCase) ||
                string.Equals(requestedWith, "XMLHttpRequest", StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }

            var accept = Request.Headers.Accept.ToString();
            return accept.Contains("application/json", StringComparison.OrdinalIgnoreCase);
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
                var apiresponse = await _client.GetUserProfileFullAsync(HttpContext.RequestAborted);
                var vm = new UpdateProfileVM
                {
                    Email = apiresponse?.Email,
                    Full_Name = apiresponse?.Full_Name ?? string.Empty,
                    Age = apiresponse?.Age ?? 0,
                    Avatar = apiresponse?.Avatar
                };

                return View(vm);
            }
            catch (Exception ex)
            {
                return this.UiError(_errorReporter, ex, "ویرایش پروفایل — دریافت اطلاعات");
            }
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<ActionResult> Edit(UpdateProfileVM vm)
        {
            if (!ModelState.IsValid)
            {
                return View(vm);
            }

            string? uploadedAvatar = null;
            if (vm.AvatarFile != null && vm.AvatarFile.Length > 0)
            {
                var upload = await _fileUploadService.SaveAvatarAsync(vm.AvatarFile, HttpContext.RequestAborted);
                if (!upload.Success || string.IsNullOrWhiteSpace(upload.FileName))
                {
                    ModelState.AddModelError(nameof(UpdateProfileVM.AvatarFile), upload.ErrorMessage ?? "آپلود تصویر پروفایل با خطا مواجه شد");
                    return View(vm);
                }

                uploadedAvatar = upload.FileName;
            }

            string? oldAvatar = null;
            string fullName = vm.Full_Name.Trim();

            try
            {
                var current = await _client.GetUserProfileFullAsync(HttpContext.RequestAborted);
                oldAvatar = current?.Avatar;
                vm.Email ??= current?.Email;

                var avatarToSave = uploadedAvatar ?? oldAvatar;

                var response = await _client.UpdateUserProfileAsync(
                    new UpdateProfileRequestDto
                    {
                        Full_Name = fullName,
                        Age = vm.Age,
                        Avatar = avatarToSave
                    },
                    HttpContext.RequestAborted);

                if (!response.SuccessFul)
                {
                    if (uploadedAvatar != null)
                    {
                        _fileUploadService.DeleteAvatar(uploadedAvatar);
                    }

                    vm.Avatar = oldAvatar;
                    vm.Email = current?.Email ?? vm.Email;
                    ModelState.AddModelError(string.Empty, response.Message ?? "ذخیره تغییرات پروفایل با خطا مواجه شد");
                    return View(vm);
                }
            }
            catch (Easy_Learn.UI.Services.Base.ApiException ex)
            {
                if (uploadedAvatar != null)
                {
                    _fileUploadService.DeleteAvatar(uploadedAvatar);
                }

                ModelState.AddModelError(string.Empty, ex.ToUserMessage());
                return View(vm);
            }
            catch (Exception)
            {
                if (uploadedAvatar != null)
                {
                    _fileUploadService.DeleteAvatar(uploadedAvatar);
                }

                ModelState.AddModelError(string.Empty, "خطا در ذخیره تغییرات پروفایل");
                return View(vm);
            }

            if (uploadedAvatar != null &&
                !string.IsNullOrWhiteSpace(oldAvatar) &&
                !string.Equals(oldAvatar, uploadedAvatar, StringComparison.Ordinal))
            {
                _fileUploadService.DeleteAvatar(oldAvatar);
            }

            await RefreshGivenNameClaimAsync(fullName);

            TempData["Success"] = "اطلاعات پروفایل با موفقیت به‌روزرسانی شد";
            return RedirectToAction(nameof(Index));
        }

        private async Task RefreshGivenNameClaimAsync(string fullName)
        {
            if (User.Identity is not ClaimsIdentity existingIdentity || !existingIdentity.IsAuthenticated)
            {
                return;
            }

            var authService = HttpContext.RequestServices?.GetService(typeof(IAuthenticationService)) as IAuthenticationService;
            if (authService == null)
            {
                return;
            }

            var claims = existingIdentity.Claims
                .Where(c => c.Type != ClaimTypes.GivenName)
                .ToList();
            claims.Add(new Claim(ClaimTypes.GivenName, fullName));

            var scheme = string.IsNullOrWhiteSpace(existingIdentity.AuthenticationType)
                ? CookieAuthenticationDefaults.AuthenticationScheme
                : existingIdentity.AuthenticationType;

            var updatedIdentity = new ClaimsIdentity(
                claims,
                scheme,
                existingIdentity.NameClaimType,
                existingIdentity.RoleClaimType);

            var authResult = await authService.AuthenticateAsync(
                HttpContext,
                CookieAuthenticationDefaults.AuthenticationScheme);

            await authService.SignInAsync(
                HttpContext,
                CookieAuthenticationDefaults.AuthenticationScheme,
                new ClaimsPrincipal(updatedIdentity),
                properties: authResult?.Properties);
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
                var questionsTask = _client.GetForUser2Async(HttpContext.RequestAborted);
                var answersTask = _client.GetForUserAsync(HttpContext.RequestAborted);

                await Task.WhenAll(questionsTask, answersTask);

                var apiresponse = questionsTask.Result;
                var apiresponse2 = answersTask.Result;

                var map = apiresponse is null
                    ? new List<GetQuestionCourseListVM>()
                    : _mapper.Map<List<GetQuestionCourseListVM>>(apiresponse) ?? new List<GetQuestionCourseListVM>();
                var map2 = apiresponse2 is null
                    ? new List<GetAnswerQuestionListVM>()
                    : _mapper.Map<List<GetAnswerQuestionListVM>>(apiresponse2) ?? new List<GetAnswerQuestionListVM>();

                return View(new Answers_QuestionsVM { GetAnswers = map2, GetQuestions = map });
            }
            catch (Exception ex)
            {
                return this.UiError(_errorReporter, ex, "پرسش‌ها و پاسخ‌های کاربر");
            }
        }
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> MarkAllNotificationsRead()
        {
            var isAjax = IsAjaxRequest();
            try
            {
                await _client.MarkAllNotificationsReadAsync(HttpContext.RequestAborted);
                _notificationBadgeService.Invalidate(User);

                if (isAjax)
                {
                    return Json(new { success = true });
                }

                TempData["Success"] = "همه اعلان‌ها به عنوان خوانده‌شده علامت‌گذاری شدند";
                return RedirectToAction(nameof(Notifications));
            }
            catch (Easy_Learn.UI.Services.Base.ApiException ex)
            {
                if (isAjax)
                {
                    var statusCode = ex.StatusCode is >= 400 and <= 599 ? ex.StatusCode : StatusCodes.Status400BadRequest;
                    return StatusCode(statusCode, new { success = false, message = ex.ToUserMessage() });
                }

                TempData["Error"] = ex.ToUserMessage();
                return RedirectToAction(nameof(Notifications));
            }
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteNotification(int id)
        {
            var isAjax = IsAjaxRequest();
            try
            {
                await _client.DeleteNotificationAsync(id, HttpContext.RequestAborted);
                _notificationBadgeService.Invalidate(User);

                if (isAjax)
                {
                    return Json(new { success = true, id });
                }

                TempData["Success"] = "اعلان حذف شد";
                return RedirectToAction(nameof(Notifications));
            }
            catch (Easy_Learn.UI.Services.Base.ApiException ex)
            {
                if (isAjax)
                {
                    var statusCode = ex.StatusCode is >= 400 and <= 599 ? ex.StatusCode : StatusCodes.Status400BadRequest;
                    return StatusCode(statusCode, new { success = false, message = ex.ToUserMessage() });
                }

                TempData["Error"] = ex.ToUserMessage();
                return RedirectToAction(nameof(Notifications));
            }
        }

        [HttpGet]
        [Route("Notifications")]
        public async Task<ActionResult> Notifications()
        {
            try
            {
                var apiresponse = await _client.GetUserNotificationsFullAsync(HttpContext.RequestAborted)
                    ?? new List<UserNotificationItemDto>();

                var map = _mapper.Map<List<GetNotificationVM>>(apiresponse.OrderByDescending(a => a.Id))
                    ?? new List<GetNotificationVM>();

                return View(map);
            }
            catch (Exception ex)
            {
                return this.UiError(_errorReporter, ex, "اعلان‌های کاربر");
            }
        }

        [HttpGet]
        [Route("Noifications")]
        public IActionResult LegacyNotificationsRedirect() => RedirectPermanent("/Notifications");

        [HttpPost]
        [ValidateAntiForgeryToken]
        [Route("DeleteAllNotifications")]
        public async Task<ActionResult> DeleteAllNotifications()
        {
            try
            {
                await _client.DeleteAllForUserAsync(HttpContext.RequestAborted);
                _notificationBadgeService.Invalidate(User);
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
