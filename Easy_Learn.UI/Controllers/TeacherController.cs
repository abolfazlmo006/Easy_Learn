using Microsoft.AspNetCore.Mvc;
using System.Net.Http.Headers;
using System.Security.Claims;
using Easy_Learn.UI.Services;
using Easy_Learn.UI.Services.Base;

namespace Easy_Learn.UI.Controllers
{
    [Authorize(Policy = PolicyNames.TeacherOnly)]
    public class TeacherController : Controller
    {
        private readonly IClient _client;
        private readonly IMapper _mapper;
        private readonly IUiErrorReporter _errorReporter;
        public TeacherController(IClient client, IMapper mapper, IUiErrorReporter errorReporter)
        {
            _client = client;
            _mapper = mapper;
            _errorReporter = errorReporter;
        }

        public async Task<ActionResult> Index()
        {
            _client.HttpClient.DefaultRequestHeaders.Authorization =
                   new AuthenticationHeaderValue("Bearer", User.FindFirstValue(ClaimTypes.NameIdentifier));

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
            _client.HttpClient.DefaultRequestHeaders.Authorization =
                   new AuthenticationHeaderValue("Bearer", User.FindFirstValue(ClaimTypes.NameIdentifier));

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
            _client.HttpClient.DefaultRequestHeaders.Authorization =
                   new AuthenticationHeaderValue("Bearer", User.FindFirstValue(ClaimTypes.NameIdentifier));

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

            SetPagination(paged.Page, paged.PageSize, paged.TotalCount);
            return View(paged.Items ?? new List<TeacherQuestionVM>());
        }

        public async Task<ActionResult> Answer(int id)
        {
            _client.HttpClient.DefaultRequestHeaders.Authorization =
                   new AuthenticationHeaderValue("Bearer", User.FindFirstValue(ClaimTypes.NameIdentifier));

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
            _client.HttpClient.DefaultRequestHeaders.Authorization =
                   new AuthenticationHeaderValue("Bearer", User.FindFirstValue(ClaimTypes.NameIdentifier));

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
            _client.HttpClient.DefaultRequestHeaders.Authorization =
                   new AuthenticationHeaderValue("Bearer", User.FindFirstValue(ClaimTypes.NameIdentifier));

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

            SetPagination(paged.Page, paged.PageSize, paged.TotalCount);
            return View(paged.Items ?? new List<TeacherCommentVM>());
        }

        public async Task<ActionResult> Sales(int page = 1, int pageSize = 10)
        {
            _client.HttpClient.DefaultRequestHeaders.Authorization =
                   new AuthenticationHeaderValue("Bearer", User.FindFirstValue(ClaimTypes.NameIdentifier));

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

            SetPagination(sales.Page, sales.PageSize, sales.TotalItems);
            return View(sales);
        }

        private void SetPagination(int page, int pageSize, int totalCount)
        {
            var totalPages = pageSize > 0 ? (int)Math.Ceiling((double)totalCount / pageSize) : 0;
            ViewBag.Page = page;
            ViewBag.PageSize = pageSize;
            ViewBag.TotalCount = totalCount;
            ViewBag.TotalPages = totalPages;
            ViewBag.HasPrevious = page > 1;
            ViewBag.HasNext = page < totalPages;

            ViewData["RouteValues"] = new Dictionary<string, string>
            {
                ["pageSize"] = pageSize.ToString()
            };
        }
        public async Task<ActionResult> CreateCourse()
        {

            var category = await _client.GetAsync(HttpContext.RequestAborted);
            var categorymap = _mapper.Map<List<GetCategoryVM>>(category);

            ViewBag.category = categorymap;

            return View("Create");
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<object> CreateCourse(CreateCourseVM vM)
        {
            var category = await _client.GetAsync(HttpContext.RequestAborted);
            var categorymap = _mapper.Map<List<GetCategoryVM>>(category);
            if (!ModelState.IsValid)
            {
                ViewBag.category = categorymap;
                return View("Create", vM);
            }
            try
            {
                var name = Path.GetExtension(vM.Image.FileName).ToLower();
                if (name != ".png" && name != ".jpeg" && name != ".jpg")
                {
                    ModelState.AddModelError("Image", "فرمت های قابل قبول (png,jpg,jpeg)");
                    ViewBag.category = categorymap;
                    return View("Create", vM);
                }

                var map = _mapper.Map<CreateCourseDto>(vM);
                map.Image = Path.GetFileName(vM.Image.FileName);
                map.Prerequisite = vM.TodoItems;
                _client.HttpClient.DefaultRequestHeaders.Authorization =
                   new AuthenticationHeaderValue("Bearer", User.FindFirstValue(ClaimTypes.NameIdentifier));

                var apiresponse = await _client.CoursePOSTAsync(map, HttpContext.RequestAborted);
                if (apiresponse.SuccessFul)
                {
                    string filePath2 = Path.Combine(Directory.GetCurrentDirectory(),
                    "wwwroot",
                    "Images",
                    "course",
                    map.Image);
                    using (var stream = new FileStream(filePath2, FileMode.Create))
                    {
                        vM.Image.CopyTo(stream);
                    }

                    return RedirectToAction(nameof(Index));
                }
                else
                {
                    if (apiresponse.Errors != null)
                    {
                        ViewBag.error = apiresponse.Errors;
                    }
                    else
                    {
                        ViewBag.Message = apiresponse.Message;
                    }
                    ViewBag.category = categorymap;
                    return View("Create", vM);
                }

            }
            catch (Exception ex)
            {
                _errorReporter.Report(ex, "ایجاد دوره توسط مدرس", $"Course={vM?.Name}");
                ViewBag.category = categorymap;
                return View("Create", vM);
            }
        }

        public async Task<ActionResult> Manage()
        {
            _client.HttpClient.DefaultRequestHeaders.Authorization =
                   new AuthenticationHeaderValue("Bearer", User.FindFirstValue(ClaimTypes.NameIdentifier));

            var apiresponse = await _client.GetByTeacherAsync(HttpContext.RequestAborted);
            var map = _mapper.Map<List<CourseListVM>>(apiresponse);

            return View(map);
        }

        public async Task<ActionResult> ManageCourse(int Id)
        {
            ViewData["ID"] = Id;
            var apiresponse = await _client.GetByCourse2Async(Id, HttpContext.RequestAborted);

            var map = _mapper.Map<List<VideosVM>>(apiresponse);
            return View(map);
        }

        [Route("Teacher/ManageCourse/{CourseId:int}/EditVideo/{Id:int}")]
        public async Task<ActionResult> EditVideo(int CourseId, int Id)
        {
            var apiresponse = await _client.GetByCourse2Async(CourseId, HttpContext.RequestAborted);
            var video = apiresponse.FirstOrDefault(v => v.Id == Id);
            if (video == null)
            {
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

            try
            {
                if (vM.Video != null)
                {
                    var ext = Path.GetExtension(vM.Video.FileName).ToLower();
                    if (ext != ".mp4" && ext != ".mkv")
                    {
                        ModelState.AddModelError("Video", "فرمت‌های قابل قبول (mp4, mkv)");
                        return View(vM);
                    }

                    addressVideo = Path.GetFileName(vM.Video.FileName);
                    string filePath2 = Path.Combine(Directory.GetCurrentDirectory(),
                        "wwwroot",
                        "Videos",
                        addressVideo);
                    using (var stream = new FileStream(filePath2, FileMode.Create))
                    {
                        vM.Video.CopyTo(stream);
                    }

                    // Delete old video file
                    string oldPath = Path.Combine(Directory.GetCurrentDirectory(),
                        "wwwroot",
                        "Videos",
                        vM.OldVideoAddress);
                    if (System.IO.File.Exists(oldPath))
                    {
                        System.IO.File.Delete(oldPath);
                    }
                }

                _client.HttpClient.DefaultRequestHeaders.Authorization =
                    new AuthenticationHeaderValue("Bearer", User.FindFirstValue(ClaimTypes.NameIdentifier));

                var dto = new CreateVideoDto
                {
                    VideoTitle = vM.VideoTitle,
                    VideoAddress = addressVideo
                };

                var apiresponse = await _client.VideoPUTAsync(Id, dto, HttpContext.RequestAborted);

                if (apiresponse.SuccessFul)
                {
                    return RedirectToAction(nameof(ManageCourse), new { Id = CourseId });
                }
                else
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
            }
            catch (Exception ex)
            {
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
            try
            {
                var name = Path.GetExtension(vM.Video.FileName).ToLower();
                if (name != ".mp4" && name != ".mkv")
                {
                    ModelState.AddModelError("Video", "فرمت های قابل قبول (mp4,mkv)");
                    return View(vM);
                }
                _client.HttpClient.DefaultRequestHeaders.Authorization =
                   new AuthenticationHeaderValue("Bearer", User.FindFirstValue(ClaimTypes.NameIdentifier));
                var map = _mapper.Map<CreateVideoDto>(vM);
                map.VideoAddress = Path.GetFileName(vM.Video.FileName);

                var apiresponse = await _client.VideoPOSTAsync(Id, map, HttpContext.RequestAborted);
                if (apiresponse.SuccessFul)
                {
                    string filePath2 = Path.Combine(Directory.GetCurrentDirectory(),
                    "wwwroot",
                    "Videos",
                    map.VideoAddress);
                    using (var stream = new FileStream(filePath2, FileMode.Create))
                    {
                        vM.Video.CopyTo(stream);
                    }
                    return RedirectToAction(nameof(ManageCourse), new { Id = Id });
                }
                else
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

            }
            catch (Exception ex)
            {
                _errorReporter.Report(ex, "ویرایش ویدیو توسط مدرس", $"VideoId={Id}");
                return View(vM);
            }

        }

        [Route("Teacher/ManageCourse/{Id:int}/DeleteVideo/{VideoId:int}/{Video}")]
        public async Task<ActionResult> DeleteVideo(int Id, int VideoId, string Video)
        {
            _client.HttpClient.DefaultRequestHeaders.Authorization =
                   new AuthenticationHeaderValue("Bearer", User.FindFirstValue(ClaimTypes.NameIdentifier));

            string filePath = Path.Combine(Directory.GetCurrentDirectory(),
                "wwwroot",
                "Videos",
                Video);
            if (System.IO.File.Exists(filePath))
            {
                System.IO.File.Delete(filePath);
            }

            try
            {
                await _client.VideoDELETEAsync(VideoId, HttpContext.RequestAborted);
            }
            catch (Easy_Learn.UI.Services.Base.ApiException ex)
            {
                TempData["Error"] = ex.ToUserMessage();
            }

            return RedirectToAction(nameof(ManageCourse), new { Id = Id });
        }

        public async Task<ActionResult> EditCourse(int Id)
        {
            var course = await _client.CourseGETAsync(Id, HttpContext.RequestAborted);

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

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<ActionResult> EditCourse(int Id, UpdateCourseVM vM)
        {
            var category = await _client.GetAsync(HttpContext.RequestAborted);
            var categorymap = _mapper.Map<List<GetCategoryVM>>(category);
            if (!ModelState.IsValid)
            {
                ViewBag.category = categorymap;
                return View(vM);
            }
            try
            {
                if (vM.Image != null)
                {
                    var name = Path.GetExtension(vM.Image.FileName).ToLower();
                    if (name != ".png" && name != ".jpeg" && name != ".jpg")
                    {
                        ModelState.AddModelError("Image", "فرمت های قابل قبول (png,jpg,jpeg)");
                        ViewBag.category = categorymap;
                        return View(vM);
                    }
                }


                var map = _mapper.Map<UpdateCourseDto>(vM);
                if (vM.Image == null)
                {
                    map.Image = vM.OldImage;
                }

                map.Prerequisite = vM.TodoItems;

                _client.HttpClient.DefaultRequestHeaders.Authorization =
                   new AuthenticationHeaderValue("Bearer", User.FindFirstValue(ClaimTypes.NameIdentifier));

                var apiresponse = await _client.CoursePUTAsync(Id, map, HttpContext.RequestAborted);

                if (vM.Image != null)
                {
                    map.Image = Path.GetFileName(vM.Image.FileName);
                    string filePath2 = Path.Combine(Directory.GetCurrentDirectory(),
                    "wwwroot",
                    "Images",
                    "course",
                    map.Image);
                    using (var stream = new FileStream(filePath2, FileMode.Create))
                    {
                        vM.Image.CopyTo(stream);
                    }
                    string filePath = Path.Combine(Directory.GetCurrentDirectory(),
                "wwwroot",
                "Images",
                    "course",
                vM.OldImage);
                    if (System.IO.File.Exists(filePath))
                    {
                        System.IO.File.Delete(filePath);
                    }
                }

                if (apiresponse.SuccessFul)
                {
                    return RedirectToAction(nameof(Index));
                }
                else
                {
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
                ViewBag.Message = "این دوره توسط کاربر دیگری تغییر کرده است؛ لطفاً صفحه را دوباره بارگذاری کرده و ویرایش را مجدداً انجام دهید";
                ViewBag.category = categorymap;
                return View(vM);
            }
            catch (Exception ex)
            {
                _errorReporter.Report(ex, "ویرایش دوره توسط مدرس", $"CourseId={Id}, Course={vM?.Name}");
                ViewBag.category = categorymap;
                return View(vM);
            }
        }
    }
}
