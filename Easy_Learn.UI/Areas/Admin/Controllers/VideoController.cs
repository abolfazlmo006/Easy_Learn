using Easy_Learn.UI.Helpers;
using Easy_Learn.UI.Services;
using Easy_Learn.UI.Services.Base;
using Easy_Learn.UI.Services.FileUpload;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;

namespace Easy_Learn.UI.Areas.Admin.Controllers
{
    [Area("Admin")]
    [Authorize(Policy = PolicyNames.AdminOnly)]
    public class VideoController : Controller
    {
        private readonly IClient _client;
        private readonly IMapper _mapper;
        private readonly IUiErrorReporter _errorReporter;
        private readonly FileUploadService _fileUploadService;
        public VideoController(IClient client, IMapper mapper, IUiErrorReporter errorReporter, FileUploadService fileUploadService)
        {
            _client = client;
            _mapper = mapper;
            _errorReporter = errorReporter;
            _fileUploadService = fileUploadService;
        }

        public async Task<ActionResult> Index()
        {
            try
            {
                var apiresponse = await _client.GetByAdmin3Async(HttpContext.RequestAborted);
                var map = _mapper.Map<List<VideosVM>>(apiresponse);

                return View(map);
            }
            catch (Exception ex)
            {
                return this.UiError(_errorReporter, ex, "مدیریت ویدیوها — دریافت لیست");
            }
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<ActionResult> Verify(int Id)
        {
            try
            {
                await _client.VerifyGET2Async(Id, HttpContext.RequestAborted);
                TempData["Success"] = "ویدیو تأیید شد";
            }
            catch (ApiException ex)
            {
                TempData["Error"] = ex.ToUserMessage();
            }

            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<ActionResult> Delete(int id)
        {
            try
            {
                await _client.VideoDELETEAsync(id, HttpContext.RequestAborted);
                TempData["Success"] = "ویدیو حذف شد";
            }
            catch (ApiException ex)
            {
                TempData["Error"] = ex.ToUserMessage();
            }

            return RedirectToAction(nameof(Index));
        }

        public async Task<ActionResult> Edit(int id)
        {
            try
            {
                var videos = await _client.GetByAdmin3Async(HttpContext.RequestAborted);
                var video = videos?.FirstOrDefault(v => v.Id == id);
                if (video == null)
                {
                    TempData["Error"] = "ویدیو مورد نظر یافت نشد";
                    return RedirectToAction(nameof(Index));
                }

                return View(new EditVideoVM
                {
                    Id = video.Id,
                    VideoTitle = video.VideoTitle,
                    OldVideoAddress = video.VideoAddress
                });
            }
            catch (Exception ex)
            {
                return this.UiError(_errorReporter, ex, "ویرایش ویدیو توسط ادمین — دریافت اطلاعات", $"id={id}");
            }
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<ActionResult> Edit(int id, EditVideoVM vM)
        {
            if (!ModelState.IsValid)
            {
                return View(vM);
            }

            var address = vM.OldVideoAddress;
            UploadResult? upload = null;
            try
            {
                if (vM.Video != null)
                {
                    upload = await _fileUploadService.SaveVideoAsync(vM.Video, HttpContext.RequestAborted);
                    if (!upload.Success)
                    {
                        ModelState.AddModelError("Video", upload.ErrorMessage!);
                        return View(vM);
                    }

                    address = upload.FileName!;
                }

                var response = await _client.VideoPUTAsync(id, new CreateVideoDto
                {
                    VideoTitle = vM.VideoTitle,
                    VideoAddress = address
                }, HttpContext.RequestAborted);

                if (response.SuccessFul)
                {
                    if (upload != null)
                    {
                        _fileUploadService.DeleteVideo(vM.OldVideoAddress);
                    }

                    TempData["Success"] = "ویدیو با موفقیت ویرایش شد";
                    return RedirectToAction(nameof(Index));
                }

                if (upload != null)
                {
                    _fileUploadService.DeleteVideo(upload.FileName);
                }

                ViewBag.Message = response.Message;
                return View(vM);
            }
            catch (Exception ex)
            {
                if (upload != null)
                {
                    _fileUploadService.DeleteVideo(upload.FileName);
                }

                _errorReporter.Report(ex, "ویرایش ویدیو توسط ادمین", $"videoId={id}");
                ViewBag.Message = "ویرایش ویدیو با خطا مواجه شد";
                return View(vM);
            }
        }
    }
}
