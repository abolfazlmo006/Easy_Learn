using Easy_Learn.UI.Services;
using Easy_Learn.UI.Services.Base;
using Microsoft.AspNetCore.Mvc;
using System.Net.Http.Headers;
using System.Security.Claims;

namespace Easy_Learn.UI.Areas.Admin.Controllers
{
    [Area("Admin")]
    [Authorize(Policy = PolicyNames.AdminOnly)]
    public class CommentController : Controller
    {
        private readonly IClient _client;
        private readonly IMapper _mapper;
        public CommentController(IClient client, IMapper mapper)
        {
            _client = client;
            _mapper = mapper;
        }

        public async Task<ActionResult> Index()
        {
            _client.HttpClient.DefaultRequestHeaders.Authorization =
                new AuthenticationHeaderValue("Bearer", User.FindFirstValue(ClaimTypes.NameIdentifier));
            var apirespone = await _client.GetByAdminAsync();
            var map = _mapper.Map<List<CommentsVM>>(apirespone);
            return View(map);
        }

        public async Task<ActionResult> Delete(int Id)
        {
            _client.HttpClient.DefaultRequestHeaders.Authorization =
                new AuthenticationHeaderValue("Bearer", User.FindFirstValue(ClaimTypes.NameIdentifier));
            try
            {
                await _client.CommentDELETEAsync(Id);
                TempData["Success"] = "نظر حذف شد";
            }
            catch (ApiException ex)
            {
                TempData["Error"] = ex.ToUserMessage();
            }

            return RedirectToAction(nameof(Index));
        }

        public async Task<ActionResult> Verify(int Id)
        {
            _client.HttpClient.DefaultRequestHeaders.Authorization =
                new AuthenticationHeaderValue("Bearer", User.FindFirstValue(ClaimTypes.NameIdentifier));
            try
            {
                await _client.VerifyGETAsync(Id);
                TempData["Success"] = "نظر تایید شد";
            }
            catch (ApiException ex)
            {
                TempData["Error"] = ex.ToUserMessage();
            }
            return RedirectToAction(nameof(Index));
        }
    }
}
