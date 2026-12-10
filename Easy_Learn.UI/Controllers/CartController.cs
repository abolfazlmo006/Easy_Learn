global using Microsoft.AspNetCore.Authorization;
using Easy_Learn.UI.Services;
using Easy_Learn.UI.Services.Base;
using Microsoft.AspNetCore.Mvc;
using System.Net.Http.Headers;
using System.Security.Claims;

namespace Easy_Learn.UI.Controllers
{
    [Authorize]
    public class CartController : Controller
    {
        private readonly IClient _client;
        private readonly IMapper _mapper;
        public CartController(IClient client, IMapper mapper)
        {
            _client = client;
            _mapper = mapper;
        }
        [Route("ShowCart")]
        public async Task<ActionResult> ShowCart()
        {
            _client.HttpClient.DefaultRequestHeaders.Authorization =
                new AuthenticationHeaderValue("Bearer", User.FindFirstValue(ClaimTypes.NameIdentifier));
            var apiresponse = await _client.GetOrderAsync(HttpContext.RequestAborted);
            var map = _mapper.Map<GetOrderDetailVM>(apiresponse);
            return View(map);
        }

        [HttpPost, Route("AddToCart/{Id:int}")]
        public async Task<ActionResult> AddToCart(int Id)
        {
            _client.HttpClient.DefaultRequestHeaders.Authorization =
                new AuthenticationHeaderValue("Bearer", User.FindFirstValue(ClaimTypes.NameIdentifier));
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
            _client.HttpClient.DefaultRequestHeaders.Authorization =
                new AuthenticationHeaderValue("Bearer", User.FindFirstValue(ClaimTypes.NameIdentifier));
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
            _client.HttpClient.DefaultRequestHeaders.Authorization =
                new AuthenticationHeaderValue("Bearer", User.FindFirstValue(ClaimTypes.NameIdentifier));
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
        public async Task<ActionResult> OrderHistory()
        {
            _client.HttpClient.DefaultRequestHeaders.Authorization =
                new AuthenticationHeaderValue("Bearer", User.FindFirstValue(ClaimTypes.NameIdentifier));
            var apiresponse = await _client.GetOrderHistoriesAsync(HttpContext.RequestAborted);
            var map = _mapper.Map<List<GetOrderListVM>>(apiresponse);
            return View(map);
        }

        [Route("OrderHistoryDetail/{orderId:int}")]
        public async Task<ActionResult> OrderHistoryDetail(int orderId)
        {
            _client.HttpClient.DefaultRequestHeaders.Authorization =
                new AuthenticationHeaderValue("Bearer", User.FindFirstValue(ClaimTypes.NameIdentifier));
            var apiresponse = await _client.GetOrderHistoryDetailAsync(orderId, HttpContext.RequestAborted);
            ViewData["OrderId"] = orderId;
            ViewData["TotalPrice"] = apiresponse?.FirstOrDefault()?.TotalPrice ?? 0m;
            return View(apiresponse);
        }
    }
}
