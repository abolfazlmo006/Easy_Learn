using Easy_Learn.UI.Helpers;
using Easy_Learn.UI.Services;
using Easy_Learn.UI.Services.Base;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;

namespace Easy_Learn.UI.Areas.Admin.Controllers
{
    [Area("Admin")]
    [Authorize(Policy = PolicyNames.AdminOnly)]
    public class CommentController : Controller
    {
        private readonly IClient _client;
        private readonly IMapper _mapper;
        private readonly IUiErrorReporter _errorReporter;
        public CommentController(IClient client, IMapper mapper, IUiErrorReporter errorReporter)
        {
            _client = client;
            _mapper = mapper;
            _errorReporter = errorReporter;
        }

        public async Task<ActionResult> Index()
        {
            try
            {
                var apirespone = await _client.GetByAdminAsync(HttpContext.RequestAborted);
                var map = _mapper.Map<List<CommentsVM>>(apirespone);
                return View(map);
            }
            catch (Exception ex)
            {
                return this.UiError(_errorReporter, ex, "مدیریت دیدگاه‌ها — دریافت لیست");
            }
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<ActionResult> Delete(int Id)
        {
            try
            {
                await _client.CommentDELETEAsync(Id, HttpContext.RequestAborted);
                TempData["Success"] = "دیدگاه حذف شد";
            }
            catch (ApiException ex)
            {
                TempData["Error"] = ex.ToUserMessage();
            }

            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<ActionResult> Verify(int Id)
        {
            try
            {
                await _client.VerifyGETAsync(Id, HttpContext.RequestAborted);
                TempData["Success"] = "دیدگاه تأیید شد";
            }
            catch (ApiException ex)
            {
                TempData["Error"] = ex.ToUserMessage();
            }
            return RedirectToAction(nameof(Index));
        }
    }
}
