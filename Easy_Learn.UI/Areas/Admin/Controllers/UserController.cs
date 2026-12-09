using Easy_Learn.UI.Services;
using Easy_Learn.UI.Services.Base;
using Easy_Learn.UI.ViewModels.UserVM;
using Microsoft.AspNetCore.Mvc;
using System.Net.Http.Headers;
using System.Security.Claims;

namespace Easy_Learn.UI.Areas.Admin.Controllers
{
    [Area("Admin")]
    [Authorize(Policy = PolicyNames.AdminOnly)]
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

        public async Task<ActionResult> Index(
            int page = 1,
            int pageSize = 10,
            string search = null,
            string role = null,
            string status = null)
        {
            _client.HttpClient.DefaultRequestHeaders.Authorization =
                new AuthenticationHeaderValue("Bearer", User.FindFirstValue(ClaimTypes.NameIdentifier));

            PagedVM<GetUserDto> paged;
            try
            {
                paged = await _client.UserManagementGetAsync(page, pageSize, search, role, status);
            }
            catch (Exception ex)
            {
                _errorReporter.Report(ex, "مدیریت کاربران — دریافت لیست", $"page={page}, search={search}");
                paged = new PagedVM<GetUserDto>();
                ViewBag.Error = "دریافت لیست کاربران از سرور با خطا مواجه شد";
            }

            var map = _mapper.Map<List<GetUserVM>>(paged.Items ?? new List<GetUserDto>());

            ViewBag.Page = paged.Page;
            ViewBag.PageSize = paged.PageSize;
            ViewBag.TotalCount = paged.TotalCount;
            ViewBag.TotalPages = paged.TotalPages;
            ViewBag.HasPrevious = paged.HasPrevious;
            ViewBag.HasNext = paged.HasNext;
            ViewBag.Search = search;
            ViewBag.Role = role;
            ViewBag.Status = status;
            return View(map);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<ActionResult> ToggleConfirm(string id)
        {
            _client.HttpClient.DefaultRequestHeaders.Authorization =
                new AuthenticationHeaderValue("Bearer", User.FindFirstValue(ClaimTypes.NameIdentifier));

            try
            {
                var response = await _client.ToggleConfirmPUTAsync(id);
                TempData[response.SuccessFul ? "Success" : "Error"] = response.Message;
            }
            catch (ApiException ex)
            {
                // 409 (stale write) or 400 (validation): show the API's message.
                TempData["Error"] = ex.ToUserMessage();
            }

            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<ActionResult> Delete(string id)
        {
            _client.HttpClient.DefaultRequestHeaders.Authorization =
                new AuthenticationHeaderValue("Bearer", User.FindFirstValue(ClaimTypes.NameIdentifier));

            try
            {
                var response = await _client.UserManagementDELETEAsync(id);
                TempData[response.SuccessFul ? "Success" : "Error"] = response.Message;
            }
            catch (ApiException ex)
            {
                TempData["Error"] = ex.ToUserMessage();
            }

            return RedirectToAction(nameof(Index));
        }

        /// <summary>User details: roles, lock state and email</summary>
        public async Task<ActionResult> Details(string id)
        {
            _client.HttpClient.DefaultRequestHeaders.Authorization =
                new AuthenticationHeaderValue("Bearer", User.FindFirstValue(ClaimTypes.NameIdentifier));

            try
            {
                var user = await _client.UserManagementGetByIdAsync(id);
                if (user == null)
                {
                    TempData["Error"] = "کاربری با این مشخصات یافت نشد";
                    return RedirectToAction(nameof(Index));
                }
                return View(user);
            }
            catch (Exception ex)
            {
                _errorReporter.Report(ex, "مدیریت کاربران — جزئیات", $"id={id}");
                TempData["Error"] = "دریافت جزئیات کاربر با خطا مواجه شد";
                return RedirectToAction(nameof(Index));
            }
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<ActionResult> UpdateRoles(string id, List<string> roles)
        {
            _client.HttpClient.DefaultRequestHeaders.Authorization =
                new AuthenticationHeaderValue("Bearer", User.FindFirstValue(ClaimTypes.NameIdentifier));

            try
            {
                var response = await _client.UpdateUserRolesAsync(new UpdateUserRolesVM
                {
                    UserId = id,
                    Roles = roles ?? new List<string>()
                });

                TempData[response.SuccessFul ? "Success" : "Error"] = response.Message;
            }
            catch (ApiException ex)
            {
                TempData["Error"] = ex.ToUserMessage();
            }

            return RedirectToAction(nameof(Details), new { id });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<ActionResult> ToggleLock(string id)
        {
            _client.HttpClient.DefaultRequestHeaders.Authorization =
                new AuthenticationHeaderValue("Bearer", User.FindFirstValue(ClaimTypes.NameIdentifier));

            try
            {
                var response = await _client.ToggleUserLockAsync(id);
                TempData[response.SuccessFul ? "Success" : "Error"] = response.Message;
            }
            catch (ApiException ex)
            {
                TempData["Error"] = ex.ToUserMessage();
            }

            return RedirectToAction(nameof(Details), new { id });
        }
    }
}
