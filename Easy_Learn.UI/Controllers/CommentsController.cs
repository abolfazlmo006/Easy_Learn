using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;
using Easy_Learn.UI.Helpers;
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


        public async Task<ActionResult> Delete(int Id, int? courseId = null)
        {
            try
            {
                await _client.CommentDELETEAsync(Id, HttpContext.RequestAborted);
                TempData["Success"] = "دیدگاه حذف شد";
            }
            catch (Exception ex)
            {
                _errorReporter.Report(ex, "حذف کامنت", $"CommentId={Id}");
                TempData["Error"] = ex is ApiException api
                    ? api.ToUserMessage()
                    : "حذف دیدگاه با خطا مواجه شد";
            }

            if (courseId != null)
            {
                return Redirect($"/Details/{courseId}");
            }

            return Redirect("/user");
        }

        public async Task<ActionResult> Edit(int Id, int? courseId = null)
        {
            ViewData["CourseId"] = courseId;
            ViewData["CommentId"] = Id;

            try
            {
                var comment = (await _client.GetByUserAsync(HttpContext.RequestAborted)).FirstOrDefault(o => o.Id == Id);

                var map = new UpdateCommentVM
                {
                    Title = comment.Title
                };

                return View(map);
            }
            catch (Exception ex)
            {
                return this.UiError(_errorReporter, ex, "ویرایش دیدگاه — دریافت اطلاعات", $"CommentId={Id}");
            }
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<ActionResult> Edit(int Id, UpdateCommentVM vM, int? courseId = null)
        {
            var map = _mapper.Map<UpdateCommentDto>(vM);
            try
            {
                var apiresponse = await _client.CommentPUTAsync(Id, map, HttpContext.RequestAborted);
                if (apiresponse.SuccessFul)
                {
                    TempData["Success"] = "دیدگاه به‌روزرسانی شد";
                }
                else if (apiresponse.Errors != null && apiresponse.Errors.Any())
                {
                    TempData["Error"] = string.Join(" ", apiresponse.Errors);
                }
                else
                {
                    TempData["Error"] = string.IsNullOrWhiteSpace(apiresponse.Message)
                        ? "به‌روزرسانی دیدگاه با خطا مواجه شد"
                        : apiresponse.Message;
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
