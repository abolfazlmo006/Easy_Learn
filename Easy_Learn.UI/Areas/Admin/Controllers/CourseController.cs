using Easy_Learn.UI.Helpers;
using Easy_Learn.UI.Services;
using Easy_Learn.UI.ViewModels.AdminVM;
using Easy_Learn.UI.ViewModels.CourseVM;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;

namespace Easy_Learn.UI.Areas.Admin.Controllers
{
    [Area("Admin")]
    [Authorize(Policy = PolicyNames.AdminOnly)]
    public class CourseController : Controller
    {
        private readonly IClient _client;
        private readonly IMapper _mapper;
        private readonly IUiErrorReporter _errorReporter;
        public CourseController(IClient client, IMapper mapper, IUiErrorReporter errorReporter)
        {
            _client = client;
            _mapper = mapper;
            _errorReporter = errorReporter;
        }

        public async Task<ActionResult> Index(int page = 1, int pageSize = 10, string search = null, string status = null)
        {
            PagedVM<AdminCourseListVM> paged;
            try
            {
                paged = await _client.AdminCoursesAsync(page, pageSize, search, status);
            }
            catch (Exception ex)
            {
                _errorReporter.Report(ex, "مدیریت دوره‌ها — دریافت لیست", $"page={page}, search={search}");
                paged = new PagedVM<AdminCourseListVM>();
                ViewBag.Error = "دریافت لیست دوره‌ها از سرور با خطا مواجه شد";
            }

            ViewBag.Page = paged.Page;
            ViewBag.PageSize = paged.PageSize;
            ViewBag.TotalCount = paged.TotalCount;
            ViewBag.TotalPages = paged.TotalPages;
            ViewBag.HasPrevious = paged.HasPrevious;
            ViewBag.HasNext = paged.HasNext;
            ViewBag.Search = search ?? "";
            ViewBag.Status = status ?? "";

            ViewData["RouteValues"] = new Dictionary<string, string>
            {
                ["pageSize"] = pageSize.ToString(),
                ["search"] = search ?? "",
                ["status"] = status ?? ""
            };

            return View(paged.Items ?? new List<AdminCourseListVM>());
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<ActionResult> VerifyCourse(int id)
        {
            try
            {
                await _client.VerifyPOSTAsync(id, HttpContext.RequestAborted);
                TempData["Success"] = "دوره تایید شد";
            }
            catch (ApiException ex)
            {
                TempData["Error"] = ex.ToUserMessage();
            }
            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<ActionResult> Reject(int id, string reason)
        {
            if (string.IsNullOrWhiteSpace(reason) || reason.Trim().Length < 5)
            {
                TempData["Error"] = "دلیل رد باید حداقل ۵ نویسه باشد";
                return RedirectToAction(nameof(Index));
            }

            try
            {
                var response = await _client.AdminRejectCourseAsync(id, reason.Trim());
                TempData[response.SuccessFul ? "Success" : "Error"] = response.Message;
            }
            catch (Exception ex)
            {
                _errorReporter.Report(ex, "رد دوره توسط ادمین", $"id={id}");
                TempData["Error"] = "رد دوره با خطا مواجه شد";
            }

            return RedirectToAction(nameof(Index));
        }

        public async Task<ActionResult> Create()
        {
            try
            {
                var category = await _client.GetAsync(HttpContext.RequestAborted);
                var categorymap = _mapper.Map<List<GetCategoryVM>>(category);
                ViewBag.category = categorymap;
                return View();
            }
            catch (Exception ex)
            {
                return this.UiError(_errorReporter, ex, "ایجاد دوره توسط ادمین — دریافت دسته‌بندی‌ها");
            }
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<ActionResult> Create(CreateCourseVM vM)
        {
            List<GetCategoryVM> categorymap;
            try
            {
                var category = await _client.GetAsync(HttpContext.RequestAborted);
                categorymap = _mapper.Map<List<GetCategoryVM>>(category);
            }
            catch (Exception ex)
            {
                return this.UiError(_errorReporter, ex, "ایجاد دوره توسط ادمین — دریافت دسته‌بندی‌ها");
            }

            if (!ModelState.IsValid)
            {
                ViewBag.category = categorymap;
                return View(vM);
            }
            try
            {
                var ext = Path.GetExtension(vM.Image.FileName).ToLower();
                if (ext != ".png" && ext != ".jpeg" && ext != ".jpg")
                {
                    ModelState.AddModelError("Image", "فرمت های قابل قبول (png,jpg,jpeg)");
                    ViewBag.category = categorymap;
                    return View(vM);
                }

                var map = _mapper.Map<CreateCourseDto>(vM);
                map.Image = Path.GetFileName(vM.Image.FileName);
                map.Prerequisite = vM.TodoItems;

                var apiresponse = await _client.CoursePOSTAsync(map, HttpContext.RequestAborted);
                if (apiresponse.SuccessFul)
                {
                    string filePath = Path.Combine(Directory.GetCurrentDirectory(),
                        "wwwroot", "Images", "course", map.Image);
                    using (var stream = new FileStream(filePath, FileMode.Create))
                    {
                        vM.Image.CopyTo(stream);
                    }
                    return RedirectToAction("Index", "Home", new { area = "Admin" });
                }
                else
                {
                    if (apiresponse.Errors != null)
                        ViewBag.error = apiresponse.Errors;
                    else
                        ViewBag.Message = apiresponse.Message;
                    ViewBag.category = categorymap;
                    return View(vM);
                }
            }
            catch (Exception ex)
            {
                _errorReporter.Report(ex, "ایجاد دوره توسط ادمین", $"Course={vM?.Name}");
                ViewBag.category = categorymap;
                return View(vM);
            }
        }

        public async Task<ActionResult> Edit(int id)
        {
            try
            {
                var courses = await _client.GetByAdmin2Async(HttpContext.RequestAborted);
                var course = courses?.FirstOrDefault(c => c.Id == id);
                if (course == null)
                {
                    TempData["Error"] = "دوره مورد نظر یافت نشد";
                    return RedirectToAction("Index", "Home", new { area = "Admin" });
                }

                var category = await _client.GetAsync(HttpContext.RequestAborted);
                ViewBag.category = _mapper.Map<List<GetCategoryVM>>(category);
                ViewBag.CourseId = id;

                var vm = new UpdateCourseVM
                {
                    Name = course.Name,
                    ShortDescription = course.ShortDescription,
                    Description = course.Description,
                    Price = course.Price,
                    Status = course.Status,
                    CourseLevel = course.CourseLevel,
                    IsFree = course.IsFree,
                    CategoryId = course.Category?.Id ?? 0,
                    OldImage = course.Image,
                    TodoItems = course.Prerequisites?.ToList() ?? new List<string>()
                };

                return View(vm);
            }
            catch (Exception ex)
            {
                _errorReporter.Report(ex, "ویرایش دوره توسط ادمین", $"id={id}");
                TempData["Error"] = "دریافت اطلاعات دوره با خطا مواجه شد";
                return RedirectToAction("Index", "Home", new { area = "Admin" });
            }
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<ActionResult> Edit(int id, UpdateCourseVM vM)
        {
            List<GetCategoryVM> categorymap;
            try
            {
                var category = await _client.GetAsync(HttpContext.RequestAborted);
                categorymap = _mapper.Map<List<GetCategoryVM>>(category);
            }
            catch (Exception ex)
            {
                return this.UiError(_errorReporter, ex, "ویرایش دوره توسط ادمین — دریافت دسته‌بندی‌ها", $"id={id}");
            }

            ViewBag.category = categorymap;
            ViewBag.CourseId = id;

            if (!ModelState.IsValid)
            {
                return View(vM);
            }

            try
            {
                if (vM.Image != null)
                {
                    var ext = Path.GetExtension(vM.Image.FileName).ToLower();
                    if (ext != ".png" && ext != ".jpeg" && ext != ".jpg")
                    {
                        ModelState.AddModelError("Image", "فرمت های قابل قبول (png,jpg,jpeg)");
                        return View(vM);
                    }
                }

                var map = _mapper.Map<UpdateCourseDto>(vM);
                if (vM.Image == null)
                {
                    map.Image = vM.OldImage;
                }
                map.Prerequisite = vM.TodoItems;

                var apiresponse = await _client.CoursePUTAsync(id, map, HttpContext.RequestAborted);
                if (apiresponse.SuccessFul)
                {
                    if (vM.Image != null)
                    {
                        map.Image = Path.GetFileName(vM.Image.FileName);
                        var newPath = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", "Images", "course", map.Image);
                        using (var stream = new FileStream(newPath, FileMode.Create))
                        {
                            vM.Image.CopyTo(stream);
                        }

                        var oldPath = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", "Images", "course", vM.OldImage ?? "");
                        if (!string.IsNullOrEmpty(vM.OldImage) && System.IO.File.Exists(oldPath))
                        {
                            System.IO.File.Delete(oldPath);
                        }
                    }

                    TempData["Success"] = "دوره با موفقیت ویرایش شد";
                    return RedirectToAction("Index", "Home", new { area = "Admin" });
                }

                if (apiresponse.Errors != null)
                    ViewBag.error = apiresponse.Errors;
                else
                    ViewBag.Message = apiresponse.Message;

                return View(vM);
            }
            catch (Exception ex)
            {
                _errorReporter.Report(ex, "ویرایش دوره توسط ادمین", $"Course={vM?.Name}");
                ViewBag.Message = "ویرایش دوره با خطا مواجه شد";
                return View(vM);
            }
        }

        public async Task<ActionResult> Verify(int Id)
        {
            try
            {
                await _client.VerifyPOSTAsync(Id, HttpContext.RequestAborted);
            }
            catch (ApiException ex)
            {
                TempData["Error"] = ex.ToUserMessage();
            }
            return RedirectToAction("Index", "Home", new { area = "Admin" });
        }

        public async Task<ActionResult> Delete(int id)
        {
            try
            {
                await _client.CourseDELETEAsync(id, HttpContext.RequestAborted);
            }
            catch (ApiException ex)
            {
                TempData["Error"] = ex.ToUserMessage();
            }
            return RedirectToAction("Index", "Home", new { area = "Admin" });
        }
    }
}
