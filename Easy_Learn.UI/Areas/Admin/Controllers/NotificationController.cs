using Easy_Learn.UI.Services;
using Easy_Learn.UI.Services.Base;
using Easy_Learn.UI.ViewModels.AdminVM;
using Microsoft.AspNetCore.Mvc;
using System.Net.Http.Headers;
using System.Security.Claims;

namespace Easy_Learn.UI.Areas.Admin.Controllers
{
    [Area("Admin")]
    [Authorize(Policy = PolicyNames.AdminOnly)]
    public class NotificationController : Controller
    {
        private readonly IClient _client;
        private readonly IUiErrorReporter _errorReporter;

        public NotificationController(IClient client, IUiErrorReporter errorReporter)
        {
            _client = client;
            _errorReporter = errorReporter;
        }

        public ActionResult Index()
        {
            return View(new BroadcastNotificationVM());
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<ActionResult> Send(BroadcastNotificationVM vM)
        {
            if (!ModelState.IsValid)
            {
                return View(nameof(Index), vM);
            }

            _client.HttpClient.DefaultRequestHeaders.Authorization =
                new AuthenticationHeaderValue("Bearer", User.FindFirstValue(ClaimTypes.NameIdentifier));

            try
            {
                var response = await _client.AdminBroadcastNotificationAsync(vM);
                TempData[response.SuccessFul ? "Success" : "Error"] = response.Message;
                return RedirectToAction(nameof(Index));
            }
            catch (Exception ex)
            {
                _errorReporter.Report(ex, "ارسال اعلان همگانی", $"audience={vM.Audience}");
                ViewBag.Error = "ارسال اعلان با خطا مواجه شد";
                return View(nameof(Index), vM);
            }
        }
    }
}
