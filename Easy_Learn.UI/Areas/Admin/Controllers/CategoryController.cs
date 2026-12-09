using Easy_Learn.UI.Services;
using Easy_Learn.UI.Services.Base;
using Easy_Learn.UI.ViewModels.CategoryVM;
using Microsoft.AspNetCore.Mvc;
using System.Net.Http.Headers;
using System.Security.Claims;

namespace Easy_Learn.UI.Areas.Admin.Controllers
{
    [Area("Admin")]
    [Authorize(Policy = PolicyNames.AdminOnly)]
    public class CategoryController : Controller
    {
        private readonly IClient _client;
        private readonly IMapper _mapper;
        public CategoryController(IClient client, IMapper mapper)
        {
            _client = client;
            _mapper = mapper;
        }

        public async Task<ActionResult> Index()
        {
            var categories = await _client.GetAsync();
            var map = _mapper.Map<List<GetCategoryVM>>(categories);
            return View(map);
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

            _client.HttpClient.DefaultRequestHeaders.Authorization =
                new AuthenticationHeaderValue("Bearer", User.FindFirstValue(ClaimTypes.NameIdentifier));

            var map = _mapper.Map<CreateCategoryDto>(vM);

            try
            {
                var response = await _client.CategoryPOSTAsync(map);

                if (response.SuccessFul)
                    return RedirectToAction(nameof(Index));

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
            var categories = await _client.GetAsync();
            var category = categories.FirstOrDefault(c => c.Id == id);
            if (category == null)
                return RedirectToAction(nameof(Index));

            var map = _mapper.Map<UpdateCategoryVM>(category);
            return View(map);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<ActionResult> Edit(int id, UpdateCategoryVM vM)
        {
            if (!ModelState.IsValid)
                return View(vM);

            _client.HttpClient.DefaultRequestHeaders.Authorization =
                new AuthenticationHeaderValue("Bearer", User.FindFirstValue(ClaimTypes.NameIdentifier));

            var map = _mapper.Map<UpdateCategoryDto>(vM);
            try
            {
                await _client.CategoryPUTAsync(id, map);
                TempData["Success"] = "دسته‌بندی با موفقیت ویرایش شد";
            }
            catch (ApiException ex)
            {
                TempData["Error"] = ex.ToUserMessage();
            }

            return RedirectToAction(nameof(Index));
        }

        public async Task<ActionResult> Delete(int id)
        {
            _client.HttpClient.DefaultRequestHeaders.Authorization =
                new AuthenticationHeaderValue("Bearer", User.FindFirstValue(ClaimTypes.NameIdentifier));

            try
            {
                await _client.CategoryDELETEAsync(id);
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
