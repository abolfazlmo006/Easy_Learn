using Easy_Learn.UI.Helpers;
using Easy_Learn.UI.Services;
using Easy_Learn.UI.Services.Base;
using Easy_Learn.UI.ViewModels.Common;
using Easy_Learn.UI.ViewModels.UserVM;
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
        private readonly ICartBadgeService? _cartBadgeService;
        public CartController(IClient client, IMapper mapper, IUiErrorReporter errorReporter, ICartBadgeService? cartBadgeService = null)
        {
            _client = client;
            _mapper = mapper;
            _errorReporter = errorReporter;
            _cartBadgeService = cartBadgeService;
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
                var response = await _client.OrderDetailPOSTAsync(Id, HttpContext.RequestAborted);
                if (response.SuccessFul)
                {
                    _cartBadgeService?.Invalidate(User);
                    TempData["Success"] = "دوره به سبد خرید اضافه شد";
                }
                else
                {
                    TempData["Error"] = string.IsNullOrWhiteSpace(response.Message)
                        ? "افزودن دوره به سبد خرید با خطا مواجه شد"
                        : response.Message;
                }
            }
            catch (ApiException ex)
            {
                TempData["Error"] = ex.ToUserMessage();
            }
            return Redirect("/ShowCart");
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<ActionResult> Delete(int Id)
        {
            try
            {
                await _client.OrderDetailDELETEAsync(Id, HttpContext.RequestAborted);
                _cartBadgeService?.Invalidate(User);
                TempData["Success"] = "دوره از سبد خرید حذف شد";
            }
            catch (ApiException ex)
            {
                TempData["Error"] = ex.ToUserMessage();
            }
            return Redirect("/ShowCart");
        }


        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<ActionResult> Pay()
        {
            // Snapshot the cart being paid before Buy clears it. This is the same
            // order Buy settles (the user's last unpaid order), and it gives the
            // result page correct data without relying on history ordering.
            GetOrderDetailVM? cart = null;
            try
            {
                cart = _mapper.Map<GetOrderDetailVM>(await _client.GetOrderAsync(HttpContext.RequestAborted));
            }
            catch (Exception ex)
            {
                // The summary is optional; the payment itself must still proceed.
                _errorReporter.Report(ex, "پرداخت — خواندن سبد خرید");
            }

            try
            {
                var response = await _client.BuyAsync(HttpContext.RequestAborted);
                if (!response.SuccessFul)
                {
                    TempData["Error"] = string.IsNullOrWhiteSpace(response.Message)
                        ? "پرداخت با خطا مواجه شد؛ لطفاً دوباره تلاش کنید"
                        : response.Message;
                    return Redirect("/ShowCart");
                }
                _cartBadgeService?.Invalidate(User);

                var vM = new PaymentSuccessVM
                {
                    OrderId = cart?.Id,
                    TotalPrice = cart?.TotalPrice ?? 0m,
                    BuyTime = DateTimeOffset.Now,
                    Courses = cart?.CourseListDtos?
                        .Select(c => new PaymentSuccessCourseVM
                        {
                            Id = c.Id,
                            Name = c.Name,
                            TeacherName = c.Teacher_Name,
                            IsFree = c.IsFree,
                            Price = c.Price
                        })
                        .ToList() ?? new List<PaymentSuccessCourseVM>()
                };

                return View("PaymentSuccess", vM);
            }
            catch (ApiException ex)
            {
                TempData["Error"] = ex.ToUserMessage();
                return Redirect("/ShowCart");
            }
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
