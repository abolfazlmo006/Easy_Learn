using Easy_Learn.Data.Entities;
using Easy_learn.WebApi.Services.Base;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Easy_learn.WebApi.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    [Authorize(Roles = "Admin")]
    public class UserManagementController : ControllerBase
    {
        private readonly IUserManagementService _userManagementService;

        public UserManagementController(IUserManagementService userManagementService)
        {
            _userManagementService = userManagementService;
        }

        /// <summary>کاربران با فیلتر (search/role/status) و صفحه‌بندی (page/pageSize)</summary>
        [HttpGet("Get")]
        public async Task<ActionResult<PagedDto<GetUserDto>>> Get(
            [FromQuery] int page = 1,
            [FromQuery] int pageSize = 10,
            [FromQuery] string search = null,
            [FromQuery] string role = null,
            [FromQuery] string status = null)
        {
            var result = await _userManagementService.GetPaged(page, pageSize, search, role, status);
            return Ok(result);
        }

        [HttpPut("ToggleConfirm/{userId}")]
        public async Task<ActionResult<Response>> ToggleConfirm(string userId)
        {
            var result = await _userManagementService.ToggleEmailConfirm(userId, User.Identity.Name);
            return Ok(result);
        }

        [HttpDelete("{userId}")]
        public async Task<ActionResult<Response>> Delete(string userId)
        {
            var result = await _userManagementService.Delete(userId, User.Identity.Name);
            return Ok(result);
        }
    }
}
