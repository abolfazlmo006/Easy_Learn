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

        public AdminController(IAdminDashboardService dashboardService)
        {
            _dashboardService = dashboardService;
        }

        [HttpGet("Dashboard")]
        public async Task<ActionResult<AdminDashboardDto>> Dashboard()
        {
            return Ok(await _dashboardService.GetDashboardAsync());
        }
    }
}
