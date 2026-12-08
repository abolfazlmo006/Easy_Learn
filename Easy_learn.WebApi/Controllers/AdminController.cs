using Easy_learn.WebApi.Contracts.Services;
using Easy_learn.WebApi.DTOs.AdminDto;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Easy_learn.WebApi.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    [Authorize(Roles = "Admin")]
    public class AdminController : ControllerBase
    {
        private readonly IAdminDashboardService _dashboardService;
        private readonly IAdminOrderService _orderService;

        public AdminController(IAdminDashboardService dashboardService, IAdminOrderService orderService)
        {
            _dashboardService = dashboardService;
            _orderService = orderService;
        }

        [HttpGet("Dashboard")]
        public async Task<ActionResult<AdminDashboardDto>> Dashboard()
        {
            return Ok(await _dashboardService.GetDashboardAsync());
        }

        /// <summary>Order list filtered by user, status and date range</summary>
        [HttpGet("Orders")]
        public async Task<ActionResult<PagedDto<AdminOrderListDto>>> Orders(
            [FromQuery] int page = 1,
            [FromQuery] int pageSize = 10,
            [FromQuery] string search = null,
            [FromQuery] string status = null,
            [FromQuery] DateTime? fromDate = null,
            [FromQuery] DateTime? toDate = null)
        {
            var result = await _orderService.GetPaged(page, pageSize, search, status, fromDate, toDate);
            return Ok(result);
        }

        /// <summary>Order report exported as CSV with the same filters</summary>
        [HttpGet("Orders/Export")]
        public async Task<ActionResult> ExportOrders(
            [FromQuery] string search = null,
            [FromQuery] string status = null,
            [FromQuery] DateTime? fromDate = null,
            [FromQuery] DateTime? toDate = null)
        {
            var csv = await _orderService.ExportCsv(search, status, fromDate, toDate);
            return Content(csv, "text/csv; charset=utf-8");
        }

        /// <summary>Details of an order with its items</summary>
        [HttpGet("Order/{id:int}")]
        public async Task<ActionResult<AdminOrderDetailDto>> Order(int id)
        {
            var order = await _orderService.GetById(id);
            if (order == null)
            {
                return NotFound();
            }
            return Ok(order);
        }
    }
}
