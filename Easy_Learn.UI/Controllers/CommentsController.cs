using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Net.Http.Headers;
using System.Security.Claims;
using Easy_Learn.UI.Services;
using Easy_Learn.UI.Services.Base;

namespace Easy_Learn.UI.Controllers
{
    [Authorize]
    public class CommentsController : Controller
    {
        private readonly IMapper _mapper;
        private readonly IClient _client;
        private readonly IUiErrorReporter _errorReporter;

        public CommentsController(IMapper mapper, IClient client, IUiErrorReporter errorReporter)
        {
            _mapper = mapper;
            _client = client;
            _errorReporter = errorReporter;
        }

        
        public async Task<ActionResult> Delete(int Id ,int? courseId = null)
        {
            _client.HttpClient.DefaultRequestHeaders.Authorization =
                new AuthenticationHeaderValue("Bearer", User.FindFirstValue(ClaimTypes.NameIdentifier));
            try
            {
                await _client.CommentDELETEAsync(Id, HttpContext.RequestAborted);
            }
            catch (Exception ex)
            {
                _errorReporter.Report(ex, "حذف کامنت", $"CommentId={Id}");
            }

            if (courseId != null)
            {
                return Redirect($"/Details/{courseId}");
            }

            return Redirect("/user");
        }

        public async Task<ActionResult> Edit(int Id , int? courseId = null)
        {
            ViewData["CourseId"] = courseId;
            ViewData["CommentId"] = Id;

            _client.HttpClient.DefaultRequestHeaders.Authorization =
                new AuthenticationHeaderValue("Bearer", User.FindFirstValue(ClaimTypes.NameIdentifier));

            var comment = (await _client.GetByUserAsync(HttpContext.RequestAborted)).FirstOrDefault(o => o.Id == Id);

            var map = new UpdateCommentVM
            {
                Title = comment.Title
            };

            return View(map);
        }
        
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<ActionResult> Edit(int Id, UpdateCommentVM vM, int? courseId = null)
        {
            var map = _mapper.Map<UpdateCommentDto>(vM);
            _client.HttpClient.DefaultRequestHeaders.Authorization =
                new AuthenticationHeaderValue("Bearer", User.FindFirstValue(ClaimTypes.NameIdentifier));
            try
            {
                var apiresponse = await _client.CommentPUTAsync(Id, map, HttpContext.RequestAborted);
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
                }
            }
            catch (ApiException ex)
            {
                // 403 not the owner / 422 invalid text.
                TempData["Error"] = ex.ToUserMessage();
            }
            if (courseId != null)
            {
                return Redirect($"/Details/{courseId}");
            }

            return Redirect("/user");
        }
    }
}
