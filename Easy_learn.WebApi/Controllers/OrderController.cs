using Easy_Learn.Application.DTOs.Order_OrderDetail_Dto;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using System.Diagnostics.CodeAnalysis;

namespace Easy_learn.WebApi.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    [Authorize(Policy = PolicyNames.AuthenticatedUser)]
    public class OrderController : ControllerBase
    {
        private readonly IOrderService _orderService;

        public OrderController(IOrderService orderService)
        {
            _orderService = orderService;
        }

        [HttpGet("GetOrder")]
        public async Task<ActionResult<GetOrderDetailDto>> GetOrder(CancellationToken cancellationToken)
        {
            var order = await _orderService.GetLastOrderByUserWithIncloude(User.Identity.Name, cancellationToken: cancellationToken);
            return Ok(order);
        }

        [HttpGet("GetOrderHistories")]
        public async Task<ActionResult<PagedDto<GetOrderListDto>>> GetOrderHistories(
            [FromQuery] int page = 1,
            [FromQuery] int pageSize = 20,
            CancellationToken cancellationToken = default)
        {
            var orders = await _orderService.GetOrdersByUser(User.Identity.Name, page, pageSize, cancellationToken: cancellationToken);

            return Ok(orders);
        }

        [HttpGet("GetOrderHistoryDetail/{OrderId}")]
        public async Task<ActionResult<List<GetOrderDetailDto>>> GetOrderHistoryDetail(int OrderId, CancellationToken cancellationToken)
        {
            var order = await _orderService.GetOrderByUserWithDetail(OrderId , User.Identity.Name, cancellationToken: cancellationToken);

            return order;
        }

        [HttpPost("Buy")]
        [ProducesResponseType(typeof(Response), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(Response), StatusCodes.Status401Unauthorized)]
        [ProducesResponseType(typeof(Response), StatusCodes.Status500InternalServerError)]
        public async Task<ActionResult<Response>> Buy(CancellationToken cancellationToken)
        {
            var result = await _orderService.Buy(User.Identity.Name, cancellationToken: cancellationToken);
            return this.ToActionResult(result);
        }
    }
}
