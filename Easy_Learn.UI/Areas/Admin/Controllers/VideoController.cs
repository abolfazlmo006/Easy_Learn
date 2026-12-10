using Easy_Learn.UI.Helpers;
using Easy_Learn.UI.Services;
using Easy_Learn.UI.Services.Base;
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
        public VideoController(IClient client, IMapper mapper, IUiErrorReporter errorReporter)
        {
            _client = client;
            _mapper = mapper;
            _errorReporter = errorReporter;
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

        public async Task<ActionResult> Verify(int Id)
        {
            try
            {
                await _client.VerifyGET2Async(Id, HttpContext.RequestAborted);
                TempData["Success"] = "ویدیو تایید شد";
            }
            catch (ApiException ex)
            {
                TempData["Error"] = ex.ToUserMessage();
            }

            return RedirectToAction(nameof(Index));
        }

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

            try
            {
                var address = vM.OldVideoAddress;
                if (vM.Video != null)
                {
                    var ext = Path.GetExtension(vM.Video.FileName).ToLower();
                    if (ext != ".mp4" && ext != ".webm" && ext != ".ogg" && ext != ".mkv")
                    {
                        ModelState.AddModelError("Video", "فرمت‌های قابل قبول: mp4, webm, ogg, mkv");
                        return View(vM);
                    }

                    address = Path.GetFileName(vM.Video.FileName);
                    var newPath = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", "Videos", address);
                    using (var stream = new FileStream(newPath, FileMode.Create))
                    {
                        vM.Video.CopyTo(stream);
                    }
                }

                var response = await _client.VideoPUTAsync(id, new CreateVideoDto
                {
                    VideoTitle = vM.VideoTitle,
                    VideoAddress = address
                }, HttpContext.RequestAborted);

                if (response.SuccessFul)
                {
                    if (vM.Video != null && !string.IsNullOrEmpty(vM.OldVideoAddress))
                    {
                        var oldPath = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", "Videos", vM.OldVideoAddress);
                        if (System.IO.File.Exists(oldPath))
                        {
                            System.IO.File.Delete(oldPath);
                        }
                    }

                    TempData["Success"] = "ویدیو با موفقیت ویرایش شد";
                    return RedirectToAction(nameof(Index));
                }

                ViewBag.Message = response.Message;
                return View(vM);
            }
            catch (Exception ex)
            {
                _errorReporter.Report(ex, "ویرایش ویدیو توسط ادمین", $"videoId={id}");
                ViewBag.Message = "ویرایش ویدیو با خطا مواجه شد";
                return View(vM);
            }
        }
    }
}
