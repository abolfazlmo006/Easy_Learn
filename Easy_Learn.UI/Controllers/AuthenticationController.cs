using AutoMapper;
using Easy_Learn.UI.Contracts;
using Humanizer;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Routing;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Security.Policy;
using System.Text.Encodings.Web;
using Easy_Learn.UI.Services;
using Easy_Learn.UI.Services.Base;

namespace Easy_Learn.UI.Controllers
{
    public class AuthenticationController : Controller
    {
        private readonly IMapper _mapper;
        private readonly IClient _client;
        private readonly JwtSecurityTokenHandler _jwtSecurityTokenHandler;
        private readonly IMessageSender _messageSender;
        private readonly ITokenStore _tokenStore;
        private readonly IUiErrorReporter _errorReporter;
        public AuthenticationController(IMapper mapper, IClient client, IMessageSender messageSender, ITokenStore tokenStore, IUiErrorReporter errorReporter)
        {
            _mapper = mapper;
            _client = client;
            _jwtSecurityTokenHandler = new JwtSecurityTokenHandler();
            _messageSender = messageSender;
            _tokenStore = tokenStore;
            _errorReporter = errorReporter;
        }

        public IActionResult Login()
        {
            if (User.Identity.IsAuthenticated)
            {
                return RedirectToAction("Index", "Home");

            }
            return View();
        }
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Login(LoginVM vM)
        {
            if (!ModelState.IsValid)
            {
                return View(vM);
            }
            var map = _mapper.Map<LoginDto>(vM);
            LoginResponse apiresponse;
            try
            {
                apiresponse = await _client.LoginAsync(map, HttpContext.RequestAborted);
            }
            catch (ApiException ex)
            {
                // 401/403: the API now reports a failed login with a real status.
                ViewBag.Message = ex.ToUserMessage();
                return View(vM);
            }
            if (!apiresponse.SuccessFul)
            {
                if (apiresponse.Errors != null)
                {
                    ViewBag.Error = apiresponse.Errors;
                }
                else
                {
                    ViewBag.Message = apiresponse.Message;
                }
                return View(vM);
            }
            if (apiresponse.Data != string.Empty)
            {
                var tokenContent = _jwtSecurityTokenHandler.ReadJwtToken(apiresponse.Data);

                // Minimal claims only: the raw JWT stays server-side in the session.
                var claims = AuthenticationClaims.Build(tokenContent, apiresponse.FullName);
                var user = new ClaimsPrincipal(new ClaimsIdentity(claims,
                    CookieAuthenticationDefaults.AuthenticationScheme));

                _tokenStore.Set(apiresponse.Data);
                if (!string.IsNullOrEmpty(apiresponse.RefreshToken))
                {
                    _tokenStore.SetRefreshToken(apiresponse.RefreshToken);
                }

                await HttpContext.SignInAsync(
                    CookieAuthenticationDefaults.AuthenticationScheme, user);

            }
            return RedirectToAction("index", "home");

        }
        public ActionResult Register()
        {
            if (User.Identity.IsAuthenticated)
            {
                return RedirectToAction("Index", "Home");
            }
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<ActionResult> Register(RegisterVM vM)
        {
            if (!ModelState.IsValid)
            {
                return View(vM);
            }

            var map = _mapper.Map<RegisterDto>(vM);
            Response apiresponse;
            try
            {
                apiresponse = await _client.RegisterAsync(map, HttpContext.RequestAborted);
            }
            catch (ApiException ex)
            {
                // 409 duplicate / 422 invalid data.
                ViewBag.Message = ex.ToUserMessage();
                return View(vM);
            }

            if (!apiresponse.SuccessFul)
            {
                if (apiresponse.Errors != null)
                {
                    ViewBag.Error = apiresponse.Errors;
                }
                else
                {
                    ViewBag.Message = apiresponse.Message;
                }
                return View(vM);
            }
            var url = Url.Action("ConfirmEmail", "Authentication", new { userName = vM.UserName, token = apiresponse.Data }, Request.Scheme);

            var htmlEmail = EmailTemplates.ConfirmEmail(vM.Full_Name, url);

            try
            {
                await _messageSender.SendEmailAsync(vM.Email, "تایید ایمیل EasyLearn", htmlEmail, true, HttpContext.RequestAborted);
            }
            catch (Exception ex)
            {
                // The account is created; only the confirmation email failed.
                _errorReporter.Report(ex, "ثبت‌نام — ارسال ایمیل تایید", $"user={vM.UserName}");
                TempData["Error"] = "ثبت‌نام انجام شد اما ارسال ایمیل تایید با خطا مواجه شد";
            }

            return View("ResponseRegister");
        }

        public async Task<ActionResult> ConfirmEmail(string Token, string userName)
        {
            var map = new ConfirmEmailDto()
            {
                Token = Token,
                UserName = userName
            };

            try
            {
                await _client.ConfirmEmailAsync(map, HttpContext.RequestAborted);
            }
            catch (ApiException ex)
            {
                TempData["Message"] = ex.ToUserMessage();
            }

            return RedirectToAction("Login", "Authentication");
        }
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<ActionResult> Logout()
        {
            // End the token family on the API before dropping it locally, so a copied
            // refresh token cannot be used after the user logs out.
            var refreshToken = _tokenStore.GetRefreshToken();
            if (!string.IsNullOrEmpty(refreshToken))
            {
                try
                {
                    await _client.RevokeAsync(new RefreshTokenDto { RefreshToken = refreshToken }, HttpContext.RequestAborted);
                }
                catch (ApiException)
                {
                    // Logout must succeed locally even when the API rejects the token.
                }
                catch (HttpRequestException)
                {
                    // ... and when the API is unreachable.
                }
                catch (TaskCanceledException)
                {
                    // ... and when the request is aborted (timeout or navigation).
                }
            }

            _tokenStore.Clear();
            await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
            return RedirectToAction("Login", "Authentication");
        }

        [HttpGet]
        [AllowAnonymous]
        public IActionResult ForgotPassword()
        {
            return View();
        }

        [HttpPost]
        [AllowAnonymous]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ForgotPassword(string email)
        {
            if (string.IsNullOrEmpty(email))
            {
                ViewBag.Message = "لطفاً ایمیل خود را وارد کنید";
                return View();
            }


            Response response;
            try
            {
                response = await _client.ForgotPasswordAsync(email, HttpContext.RequestAborted);
            }
            catch (ApiException ex)
            {
                ViewBag.Message = ex.ToUserMessage();
                return View();
            }

            // If no user exists with this email, the API returns SuccessFul=true and a generic message for security
            // but does not send a token (Data); in that case sending the email is pointless.
            if (response.SuccessFul && response.Data != null)
            {
                var url = Url.Action("ResetPassword", "Authentication", new { Email = email, token = response.Data }, Request.Scheme);

                var htmlEmail = EmailTemplates.ResetPassword(url);

                try
                {
                    await _messageSender.SendEmailAsync(email, "بازنشانی رمز عبور EasyLearn", htmlEmail, true, HttpContext.RequestAborted);
                }
                catch (Exception ex)
                {
                    _errorReporter.Report(ex, "بازیابی رمز عبور — ارسال ایمیل", $"email={email}");
                    ViewBag.Message = "ارسال ایمیل بازنشانی با خطا مواجه شد؛ لطفاً دوباره تلاش کنید";
                    return View();
                }
            }

            ViewBag.Message = response.Message;
            ViewBag.Success = response.SuccessFul;
            return View();
        }

        [HttpGet]
        [AllowAnonymous]
        public IActionResult ResetPassword(string Email, string token)
        {
            var vM = new ResetPasswordVM()
            {
                Email = Email,
                Token = token
            };
            return View(vM);
        }

        [HttpPost]
        [AllowAnonymous]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ResetPassword(ResetPasswordVM vM)
        {
            if (!ModelState.IsValid)
                return View(vM);

            var map = _mapper.Map<ResetPasswordDto>(vM);
            Response response;
            try
            {
                response = await _client.ResetPasswordAsync(map, HttpContext.RequestAborted);
            }
            catch (ApiException ex)
            {
                // 404 unknown user / 422 invalid token or weak password.
                ViewBag.Message = ex.ToUserMessage();
                return View(vM);
            }
            ViewBag.Errors = response.Errors;
            ViewBag.Message = response.Message;
            ViewBag.Success = response.SuccessFul;

            if (response.SuccessFul)
                return RedirectToAction("Login");

            return View(vM);
        }
    }
}

