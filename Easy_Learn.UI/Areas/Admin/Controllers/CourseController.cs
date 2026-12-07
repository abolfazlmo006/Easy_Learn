using Easy_Learn.UI.Services;
using Easy_Learn.UI.ViewModels.CourseVM;
using Microsoft.AspNetCore.Mvc;
using System.Net.Http.Headers;
using System.Security.Claims;

namespace Easy_Learn.UI.Areas.Admin.Controllers
{
    [Area("Admin")]
    [Authorize(Roles = "Admin")]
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

        public async Task<ActionResult> Create()
        {
            var category = await _client.GetAsync();
            var categorymap = _mapper.Map<List<GetCategoryVM>>(category);
            ViewBag.category = categorymap;
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<ActionResult> Create(CreateCourseVM vM)
        {
            var category = await _client.GetAsync();
            var categorymap = _mapper.Map<List<GetCategoryVM>>(category);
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

                _client.HttpClient.DefaultRequestHeaders.Authorization =
                    new AuthenticationHeaderValue("Bearer", User.FindFirstValue(ClaimTypes.NameIdentifier));

                var apiresponse = await _client.CoursePOSTAsync(map);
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

        public async Task<ActionResult> Verify(int Id)
        {
            _client.HttpClient.DefaultRequestHeaders.Authorization =
                new AuthenticationHeaderValue("Bearer", User.FindFirstValue(ClaimTypes.NameIdentifier));
            await _client.VerifyPOSTAsync(Id);
            return RedirectToAction("Index", "Home", new { area = "Admin" });
        }

        public async Task<ActionResult> Delete(int id)
        {
            _client.HttpClient.DefaultRequestHeaders.Authorization =
                new AuthenticationHeaderValue("Bearer", User.FindFirstValue(ClaimTypes.NameIdentifier));
            await _client.CourseDELETEAsync(id);
            return RedirectToAction("Index", "Home", new { area = "Admin" });
        }
    }
}
