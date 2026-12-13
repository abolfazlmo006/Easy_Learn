using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;
using Easy_Learn.UI.Helpers;
using Easy_Learn.UI.Services;
using Easy_Learn.UI.Services.Base;
using Easy_Learn.UI.Services.FileUpload;
using Easy_Learn.UI.ViewModels.Common;

namespace Easy_Learn.UI.Controllers
{
    [Authorize(Policy = PolicyNames.TeacherOnly)]
    public class TeacherController : Controller
    {
        private readonly IClient _client;
        private readonly IMapper _mapper;
        private readonly IUiErrorReporter _errorReporter;
        private readonly FileUploadService _fileUploadService;
        public TeacherController(IClient client, IMapper mapper, IUiErrorReporter errorReporter, FileUploadService fileUploadService)
        {
            _client = client;
            _mapper = mapper;
            _errorReporter = errorReporter;
            _fileUploadService = fileUploadService;
        }

        public async Task<ActionResult> Index()
        {
            var dashboard = new TeacherDashboardVM();
            try
            {
                dashboard = await _client.TeacherDashboardAsync();
            }
            catch (Exception ex)
            {
                _errorReporter.Report(ex, "داشبورد مدرس", "دریافت آمار");
                ViewBag.Error = "دریافت آمار داشبورد از سرور با خطا مواجه شد";
            }

            return View(dashboard);
        }

        public async Task<ActionResult> CourseDetail(int id)
        {
            try
            {
                var course = await _client.TeacherCourseDetailAsync(id);
                if (course == null)
                {
                    TempData["Error"] = "دوره‌ی مورد نظر یافت نشد";
                    return RedirectToAction(nameof(Manage));
                }
                return View(course);
            }
            catch (Exception ex)
            {
                _errorReporter.Report(ex, "جزئیات دوره‌ی مدرس", $"id={id}");
                TempData["Error"] = "دریافت جزئیات دوره با خطا مواجه شد";
                return RedirectToAction(nameof(Manage));
            }
        }

        public async Task<ActionResult> Questions(int page = 1, int pageSize = 10)
        {
            PagedVM<TeacherQuestionVM> paged;
            try
            {
                paged = await _client.TeacherQuestionsAsync(page, pageSize);
            }
            catch (Exception ex)
            {
                _errorReporter.Report(ex, "پرسش‌های دوره‌های مدرس", "دریافت لیست");
                ViewBag.Error = "دریافت پرسش‌ها از سرور با خطا مواجه شد";
                paged = new PagedVM<TeacherQuestionVM>();
            }

            SetPaginationRouteValues(paged.PageSize);
            return View(new PagedViewModel<TeacherQuestionVM>(paged.Items, paged.Page, paged.PageSize, paged.TotalCount));
        }

        public async Task<ActionResult> Answer(int id)
        {
            try
            {
                var question = await _client.TeacherQuestionDetailAsync(id);
                if (question == null)
                {
                    TempData["Error"] = "پرسش مورد نظر یافت نشد";
                    return RedirectToAction(nameof(Questions));
                }
                return View(question);
            }
            catch (Exception ex)
            {
                _errorReporter.Report(ex, "پاسخ به پرسش — جزئیات", $"id={id}");
                TempData["Error"] = "دریافت جزئیات پرسش با خطا مواجه شد";
                return RedirectToAction(nameof(Questions));
            }
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<ActionResult> Answer(int id, string description)
        {
            if (string.IsNullOrWhiteSpace(description) || description.Trim().Length < 5)
            {
                TempData["Error"] = "متن پاسخ باید حداقل ۵ نویسه باشد";
                return RedirectToAction(nameof(Answer), new { id });
            }

            try
            {
                var response = await _client.TeacherAnswerAsync(id, description.Trim());
                TempData[response.SuccessFul ? "Success" : "Error"] = response.Message;
            }
            catch (Exception ex)
            {
                _errorReporter.Report(ex, "ثبت پاسخ مدرس", $"questionId={id}");
                TempData["Error"] = "ثبت پاسخ با خطا مواجه شد";
            }

            return RedirectToAction(nameof(Answer), new { id });
        }

        public async Task<ActionResult> Comments(int page = 1, int pageSize = 10)
        {
            PagedVM<TeacherCommentVM> paged;
            try
            {
                paged = await _client.TeacherCommentsAsync(page, pageSize);
            }
            catch (Exception ex)
            {
                _errorReporter.Report(ex, "دیدگاه‌های دوره‌های مدرس", "دریافت لیست");
                ViewBag.Error = "دریافت دیدگاه‌ها از سرور با خطا مواجه شد";
                paged = new PagedVM<TeacherCommentVM>();
            }

            SetPaginationRouteValues(paged.PageSize);
            return View(new PagedViewModel<TeacherCommentVM>(paged.Items, paged.Page, paged.PageSize, paged.TotalCount));
        }

        public async Task<ActionResult> Sales(int page = 1, int pageSize = 10)
        {
            var sales = new TeacherSalesVM();
            try
            {
                sales = await _client.TeacherSalesAsync(page, pageSize);
            }
            catch (Exception ex)
            {
                _errorReporter.Report(ex, "درآمد و فروش مدرس", "دریافت گزارش");
                ViewBag.Error = "دریافت گزارش فروش از سرور با خطا مواجه شد";
            }

            SetPaginationRouteValues(sales.PageSize);
            return View(sales);
        }

        private void SetPaginationRouteValues(int pageSize)
        {
            ViewData["RouteValues"] = new Dictionary<string, string>
            {
                ["pageSize"] = pageSize.ToString()
            };
        }
        public async Task<ActionResult> CreateCourse()
        {
            try
            {
                var category = await _client.GetAsync(HttpContext.RequestAborted);
                var categorymap = _mapper.Map<List<GetCategoryVM>>(category);

                ViewBag.category = categorymap;

                return View("Create");
            }
            catch (Exception ex)
            {
                return this.UiError(_errorReporter, ex, "ایجاد دوره توسط مدرس — دریافت دسته‌بندی‌ها");
            }
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<object> CreateCourse(CreateCourseVM vM)
        {
            if (!ModelState.IsValid)
            {

                return await CreateViewWithCategoriesAsync(vM);
            }

            var upload = await _fileUploadService.SaveCourseImageAsync(vM.Image, HttpContext.RequestAborted);
            if (!upload.Success)
            {
                ModelState.AddModelError("Image", upload.ErrorMessage!);
                return await CreateViewWithCategoriesAsync(vM);
            }

            try
            {
                var map = _mapper.Map<CreateCourseDto>(vM);
                map.Image = upload.FileName;
                map.Prerequisite = vM.TodoItems;
                var apiresponse = await _client.CoursePOSTAsync(map, HttpContext.RequestAborted);
                if (apiresponse.SuccessFul)
                {
                    return View("CourseSubmitted", new ResultMessageVM
                    {
                        Title = "دوره با موفقیت ثبت شد",
                        Message = "دوره‌ی شما ثبت شد و در انتظار تأیید مدیر است. پس از تأیید، در فهرست دوره‌ها نمایش داده می‌شود.",
                        Icon = "fa-chalkboard-user",
                        PrimaryText = "مدیریت دوره‌ها",
                        PrimaryUrl = Url.Action("Manage", "Teacher"),
                        SecondaryText = "ایجاد دوره‌ی جدید",
                        SecondaryUrl = Url.Action("CreateCourse", "Teacher")
                    });
                }

                _fileUploadService.DeleteCourseImage(upload.FileName);
                if (apiresponse.Errors != null)
                {
                    ViewBag.error = apiresponse.Errors;
                }
                else
                {
                    ViewBag.Message = apiresponse.Message;
                }
                return await CreateViewWithCategoriesAsync(vM);

            }
            catch (Exception ex)
            {
                _fileUploadService.DeleteCourseImage(upload.FileName);
                _errorReporter.Report(ex, "ایجاد دوره توسط مدرس", $"Course={vM?.Name}");
                if (ex is ApiException apiException)
                {
                    // The API's validation/problem message must reach the form, not only the log.
                    ViewBag.error = new List<string> { apiException.ToUserMessage() };
                }
                return await CreateViewWithCategoriesAsync(vM);
            }
        }

        // Categories are only needed when the form is shown again. Fetching them
        // once here removes the extra API call from the successful save path and
        // keeps every re-render branch sharing the same fetch.
        private async Task<ActionResult> CreateViewWithCategoriesAsync(CreateCourseVM vM)
        {
            try
            {
                var category = await _client.GetAsync(HttpContext.RequestAborted);
                ViewBag.category = _mapper.Map<List<GetCategoryVM>>(category);
                return View("Create", vM);
            }
            catch (Exception ex)
            {
                return this.UiError(_errorReporter, ex, "ایجاد دوره توسط مدرس — دریافت دسته‌بندی‌ها");
            }
        }

        public async Task<ActionResult> Manage(int page = 1, int pageSize = 10)
        {
            try
            {
                var apiresponse = await _client.GetByTeacherAsync(page, pageSize, HttpContext.RequestAborted);
                var map = _mapper.Map<List<CourseListVM>>(apiresponse.Items);
                SetPaginationRouteValues(apiresponse.PageSize);

                return View(new TeacherCoursePageVM(
                    map,
                    apiresponse.Page,
                    apiresponse.PageSize,
                    apiresponse.TotalCount,
                    apiresponse.ApprovedCount,
                    apiresponse.PendingCount));
            }
            catch (Exception ex)
            {
                return this.UiError(_errorReporter, ex, "مدیریت دوره‌های مدرس");
            }
        }

        public async Task<ActionResult> ManageCourse(int Id)
        {
            ViewData["ID"] = Id;
            try
            {
                var apiresponse = await _client.GetByCourse2Async(Id, HttpContext.RequestAborted);

                var map = _mapper.Map<List<VideosVM>>(apiresponse);
                return View(map);
            }
            catch (Exception ex)
            {
                return this.UiError(_errorReporter, ex, "مدیریت ویدیوهای دوره", $"courseId={Id}");
            }
        }

        [Route("Teacher/ManageCourse/{CourseId:int}/EditVideo/{Id:int}")]
        public async Task<ActionResult> EditVideo(int CourseId, int Id)
        {
            try
            {
                var apiresponse = await _client.GetByCourse2Async(CourseId, HttpContext.RequestAborted);
                var video = apiresponse.FirstOrDefault(v => v.Id == Id);
                if (video == null)
                {
                    TempData["Error"] = "ویدیوی مورد نظر یافت نشد";
                    return RedirectToAction(nameof(ManageCourse), new { Id = CourseId });
                }

                var vm = new EditVideoVM
                {
                    Id = video.Id,
                    CourseId = CourseId,
                    VideoTitle = video.VideoTitle,
                    OldVideoAddress = video.VideoAddress
                };
                return View(vm);
            }
            catch (Exception ex)
            {
                return this.UiError(_errorReporter, ex, "ویرایش ویدیو — دریافت اطلاعات", $"courseId={CourseId}, videoId={Id}");
            }
        }

        [HttpPost]
        [Route("Teacher/ManageCourse/{CourseId:int}/EditVideo/{Id:int}")]
        [ValidateAntiForgeryToken]
        public async Task<ActionResult> EditVideo(int CourseId, int Id, EditVideoVM vM)
        {
            if (!ModelState.IsValid)
            {
                return View(vM);
            }

            string addressVideo = vM.OldVideoAddress;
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

                    addressVideo = upload.FileName!;
                }

                var dto = new CreateVideoDto
                {
                    VideoTitle = vM.VideoTitle,
                    VideoAddress = addressVideo
                };

                var apiresponse = await _client.VideoPUTAsync(Id, dto, HttpContext.RequestAborted);

                if (apiresponse.SuccessFul)
                {
                    if (upload != null)
                    {
                        _fileUploadService.DeleteVideo(vM.OldVideoAddress);
                    }

                    TempData["Success"] = "ویدیو با موفقیت به‌روزرسانی شد";
                    return RedirectToAction(nameof(ManageCourse), new { Id = CourseId });
                }
                else
                {
                    if (upload != null)
                    {
                        _fileUploadService.DeleteVideo(upload.FileName);
                    }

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
            }
            catch (Exception ex)
            {
                if (upload != null)
                {
                    _fileUploadService.DeleteVideo(upload.FileName);
                }

                _errorReporter.Report(ex, "ویرایش ویدیو (بدون فایل) توسط مدرس", $"VideoId={Id}");
                return View(vM);
            }
        }

        [Route("Teacher/ManageCourse/{Id:int}/CreateVideo")]
        public ActionResult createVideo(int Id)
        {
            ViewData["ID"] = Id;
            return View();
        }

        [HttpPost]
        [Route("Teacher/ManageCourse/{Id:int}/CreateVideo")]
        [ValidateAntiForgeryToken]
        public async Task<ActionResult> createVideo(int Id, CreateVideoVM vM)
        {
            if (!ModelState.IsValid)
            {
                return View(vM);
            }
            var upload = await _fileUploadService.SaveVideoAsync(vM.Video, HttpContext.RequestAborted);
            if (!upload.Success)
            {
                ModelState.AddModelError("Video", upload.ErrorMessage!);
                return View(vM);
            }

            try
            {
                var map = _mapper.Map<CreateVideoDto>(vM);
                map.VideoAddress = upload.FileName;

                var apiresponse = await _client.VideoPOSTAsync(Id, map, HttpContext.RequestAborted);
                if (apiresponse.SuccessFul)
                {
                    TempData["Success"] = "ویدیو با موفقیت ثبت شد";
                    return RedirectToAction(nameof(ManageCourse), new { Id = Id });
                }
                else
                {
                    _fileUploadService.DeleteVideo(upload.FileName);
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

            }
            catch (Exception ex)
            {
                _fileUploadService.DeleteVideo(upload.FileName);
                _errorReporter.Report(ex, "ویرایش ویدیو توسط مدرس", $"VideoId={Id}");
                return View(vM);
            }

        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [Route("Teacher/ManageCourse/{Id:int}/DeleteVideo/{VideoId:int}/{Video}")]
        public async Task<ActionResult> DeleteVideo(int Id, int VideoId, string Video)
        {
            try
            {
                // The API enforces ownership; only remove the stored file once it succeeded.
                await _client.VideoDELETEAsync(VideoId, HttpContext.RequestAborted);
                _fileUploadService.DeleteVideo(Video);
                TempData["Success"] = "ویدیو حذف شد";
            }
            catch (Easy_Learn.UI.Services.Base.ApiException ex)
            {
                TempData["Error"] = ex.ToUserMessage();
            }

            return RedirectToAction(nameof(ManageCourse), new { Id = Id });
        }

        public async Task<ActionResult> EditCourse(int Id)
        {
            try
            {
                var course = await _client.CourseGETAsync(Id, 1, 20, HttpContext.RequestAborted);

                var category = await _client.GetAsync(HttpContext.RequestAborted);
                var categorymap = _mapper.Map<List<GetCategoryVM>>(category);
                ViewBag.category = categorymap;
                ViewData["Id"] = Id;
                var map = new UpdateCourseVM
                {

                    Description = course.Description,
                    ShortDescription = course.ShortDescription,
                    IsFree = course.IsFree,
                    CourseLevel = course.CourseLevel,
                    Name = course.Name,
                    OldImage = course.Image,
                    TodoItems = course.Prerequisites.ToList(),
                    Price = course.Price,
                    Status = course.Status
                };

                return View(map);
            }
            catch (Exception ex)
            {
                return this.UiError(_errorReporter, ex, "ویرایش دوره توسط مدرس — دریافت اطلاعات", $"courseId={Id}");
            }
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<ActionResult> EditCourse(int Id, UpdateCourseVM vM)
        {
            List<GetCategoryVM> categorymap;
            try
            {
                var category = await _client.GetAsync(HttpContext.RequestAborted);
                categorymap = _mapper.Map<List<GetCategoryVM>>(category);
            }
            catch (Exception ex)
            {
                return this.UiError(_errorReporter, ex, "ویرایش دوره توسط مدرس — دریافت دسته‌بندی‌ها", $"courseId={Id}");
            }

            if (!ModelState.IsValid)
            {
                ViewBag.category = categorymap;
                return View(vM);
            }
            UploadResult? upload = null;
            try
            {
                if (vM.Image != null)
                {
                    upload = await _fileUploadService.SaveCourseImageAsync(vM.Image, HttpContext.RequestAborted);
                    if (!upload.Success)
                    {
                        ModelState.AddModelError("Image", upload.ErrorMessage!);
                        ViewBag.category = categorymap;
                        return View(vM);
                    }
                }

                var map = _mapper.Map<UpdateCourseDto>(vM);
                map.Image = upload?.FileName ?? vM.OldImage;
                map.Prerequisite = vM.TodoItems;

                var apiresponse = await _client.CoursePUTAsync(Id, map, HttpContext.RequestAborted);

                if (apiresponse.SuccessFul)
                {
                    if (upload != null)
                    {
                        _fileUploadService.DeleteCourseImage(vM.OldImage);
                    }

                    TempData["Success"] = "دوره با موفقیت به‌روزرسانی شد";
                    return RedirectToAction(nameof(Index));
                }
                else
                {
                    if (upload != null)
                    {
                        _fileUploadService.DeleteCourseImage(upload.FileName);
                    }

                    if (apiresponse.Errors != null)
                    {
                        ViewBag.Error = apiresponse.Errors;
                    }
                    else
                    {
                        ViewBag.Message = apiresponse.Message;
                    }
                    ViewBag.category = categorymap;
                    return View(vM);
                }

            }
            catch (ApiException ex) when (ex.StatusCode == 409)
            {
                // Someone else changed this course while the form was open: keep the
                // submitted values and explain how to retry instead of a generic error.
                if (upload != null)
                {
                    _fileUploadService.DeleteCourseImage(upload.FileName);
                }

                ViewBag.Message = "این دوره توسط کاربر دیگری تغییر کرده است؛ لطفاً صفحه را دوباره بارگذاری کرده و ویرایش را مجدداً انجام دهید";
                ViewBag.category = categorymap;
                return View(vM);
            }
            catch (Exception ex)
            {
                if (upload != null)
                {
                    _fileUploadService.DeleteCourseImage(upload.FileName);
                }

                _errorReporter.Report(ex, "ویرایش دوره توسط مدرس", $"CourseId={Id}, Course={vM?.Name}");
                ViewBag.category = categorymap;
                if (ex is ApiException apiException)
                {
                    ViewBag.Message = apiException.ToUserMessage();
                }
                return View(vM);
            }
        }
    }
}
