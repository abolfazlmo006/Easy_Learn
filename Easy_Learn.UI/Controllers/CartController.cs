using Easy_Learn.UI.Helpers;
using Easy_Learn.UI.Services;
using Easy_Learn.UI.Services.Base;
using Easy_Learn.UI.ViewModels.Common;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;

namespace Easy_Learn.UI.Controllers
{
    [Authorize]
    public class CartController : Controller
    {
        private readonly IClient _client;
        private readonly IMapper _mapper;
        private readonly IUiErrorReporter _errorReporter;
        public CartController(IClient client, IMapper mapper, IUiErrorReporter errorReporter)
        {
            _client = client;
            _mapper = mapper;
            _errorReporter = errorReporter;
        }
        [Route("ShowCart")]
        public async Task<ActionResult> ShowCart()
        {
            try
            {
                var apiresponse = await _client.GetOrderAsync(HttpContext.RequestAborted);
                var map = _mapper.Map<GetOrderDetailVM>(apiresponse);
                return View(map);
            }
            catch (Exception ex)
            {
                return this.UiError(_errorReporter, ex, "سبد خرید — نمایش");
            }
        }

        [HttpPost, Route("AddToCart/{Id:int}")]
        public async Task<ActionResult> AddToCart(int Id)
        {
            try
            {
                await _client.OrderDetailPOSTAsync(Id, HttpContext.RequestAborted);
            }
            catch (ApiException ex)
            {
                TempData["Error"] = ex.ToUserMessage();
            }
            return Redirect("/ShowCart");
        }

        [HttpGet]
        public async Task<ActionResult> Delete(int Id)
        {
            try
            {
                await _client.OrderDetailDELETEAsync(Id, HttpContext.RequestAborted);
            }
            catch (ApiException ex)
            {
                TempData["Error"] = ex.ToUserMessage();
            }
            return Redirect("/ShowCart");
        }


        public async Task<ActionResult> Pay()
        {
            try
            {
                await _client.BuyAsync(HttpContext.RequestAborted);
                TempData["Success"] = "خرید با موفقیت انجام شد";
            }
            catch (ApiException ex)
            {
                TempData["Error"] = ex.ToUserMessage();
            }
            return Redirect("/ShowCart");
        }

        [Route("OrderHistory")]
        public async Task<ActionResult> OrderHistory(int page = 1, int pageSize = 10)
        {
            try
            {
                var apiresponse = await _client.GetOrderHistoriesAsync(page, pageSize, HttpContext.RequestAborted);
                var map = _mapper.Map<List<GetOrderListVM>>(apiresponse.Items);
                return View(new PagedViewModel<GetOrderListVM>(map, apiresponse.Page, apiresponse.PageSize, apiresponse.TotalCount));
            }
            catch (Exception ex)
            {
                return this.UiError(_errorReporter, ex, "تاریخچه سفارش‌ها");
            }
        }

        [Route("OrderHistoryDetail/{orderId:int}")]
        public async Task<ActionResult> OrderHistoryDetail(int orderId)
        {
            try
            {
                var apiresponse = await _client.GetOrderHistoryDetailAsync(orderId, HttpContext.RequestAborted);
                ViewData["OrderId"] = orderId;
                ViewData["TotalPrice"] = apiresponse?.FirstOrDefault()?.TotalPrice ?? 0m;
                return View(apiresponse);
            }
            catch (Exception ex)
            {
                return this.UiError(_errorReporter, ex, "جزئیات سفارش", $"orderId={orderId}");
            }
        }
    }
}
