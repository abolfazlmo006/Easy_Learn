using Easy_Learn.UI.Helpers;
using Easy_Learn.UI.Services;
using Easy_Learn.UI.Services.Base;
using Easy_Learn.UI.ViewModels.CategoryVM;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;

namespace Easy_Learn.UI.Areas.Admin.Controllers
{
    [Area("Admin")]
    [Authorize(Policy = PolicyNames.AdminOnly)]
    public class CategoryController : Controller
    {
        private readonly IClient _client;
        private readonly IMapper _mapper;
        private readonly IUiErrorReporter _errorReporter;
        public CategoryController(IClient client, IMapper mapper, IUiErrorReporter errorReporter)
        {
            _client = client;
            _mapper = mapper;
            _errorReporter = errorReporter;
        }

        public async Task<ActionResult> Index()
        {
            try
            {
                var categories = await _client.GetAsync(HttpContext.RequestAborted);
                var map = _mapper.Map<List<GetCategoryVM>>(categories);
                return View(map);
            }
            catch (Exception ex)
            {
                return this.UiError(_errorReporter, ex, "مدیریت دسته‌بندی‌ها — دریافت لیست");
            }
        }

        public ActionResult Create()
        {
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<ActionResult> Create(CreateCategoryVM vM)
        {
            if (!ModelState.IsValid)
                return View(vM);

            var map = _mapper.Map<CreateCategoryDto>(vM);

            try
            {
                var response = await _client.CategoryPOSTAsync(map, HttpContext.RequestAborted);

                if (response.SuccessFul)
                {
                    TempData["Success"] = "دسته‌بندی ایجاد شد";
                    return RedirectToAction(nameof(Index));
                }

                ViewBag.Message = response.Message;
            }
            catch (ApiException ex)
            {
                ViewBag.Message = ex.ToUserMessage();
            }
            return View(vM);
        }

        public async Task<ActionResult> Edit(int id)
        {
            try
            {
                var categories = await _client.GetAsync(HttpContext.RequestAborted);
                var category = categories.FirstOrDefault(c => c.Id == id);
                if (category == null)
                    return RedirectToAction(nameof(Index));

                var map = _mapper.Map<UpdateCategoryVM>(category);
                return View(map);
            }
            catch (Exception ex)
            {
                return this.UiError(_errorReporter, ex, "ویرایش دسته‌بندی — دریافت اطلاعات", $"id={id}");
            }
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<ActionResult> Edit(int id, UpdateCategoryVM vM)
        {
            if (!ModelState.IsValid)
                return View(vM);

            var map = _mapper.Map<UpdateCategoryDto>(vM);
            try
            {
                await _client.CategoryPUTAsync(id, map, HttpContext.RequestAborted);
                TempData["Success"] = "دسته‌بندی با موفقیت ویرایش شد";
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
                await _client.CategoryDELETEAsync(id, HttpContext.RequestAborted);
                TempData["Success"] = "دسته‌بندی حذف شد";
            }
            catch (ApiException ex)
            {
                TempData["Error"] = ex.ToUserMessage();
            }
            return RedirectToAction(nameof(Index));
        }
    }
}
