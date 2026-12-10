using Easy_Learn.Domain.Entities;
using Easy_Learn.Application.Common;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace Easy_learn.WebApi.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    [Authorize(Policy = PolicyNames.AdminOnly)]
    public class UserManagementController : ControllerBase
    {
        private readonly IUserManagementService _userManagementService;

        public UserManagementController(IUserManagementService userManagementService)
        {
            _userManagementService = userManagementService;
        }

        /// <summary>Users with filters (search/role/status) and paging (page/pageSize)</summary>
        [HttpGet("Get")]
        public async Task<ActionResult<PagedDto<GetUserDto>>> Get(
            [FromQuery] int page = 1,
            [FromQuery] int pageSize = 10,
            [FromQuery] string search = null,
            [FromQuery] string role = null,
            [FromQuery] string status = null, CancellationToken cancellationToken = default)
        {
            var result = await _userManagementService.GetPaged(page, pageSize, search, role, status, cancellationToken: cancellationToken);
            return Ok(result);
        }

        [HttpPut("ToggleConfirm/{userId}")]
        [ProducesResponseType(typeof(Response), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(Response), StatusCodes.Status401Unauthorized)]
        [ProducesResponseType(typeof(Response), StatusCodes.Status403Forbidden)]
        [ProducesResponseType(typeof(Response), StatusCodes.Status404NotFound)]
        [ProducesResponseType(typeof(Response), StatusCodes.Status409Conflict)]
        [ProducesResponseType(typeof(Response), StatusCodes.Status422UnprocessableEntity)]
        public async Task<ActionResult<Response>> ToggleConfirm(string userId, CancellationToken cancellationToken)
        {
            var result = await _userManagementService.ToggleEmailConfirm(userId, User.Identity.Name, cancellationToken: cancellationToken);
            return this.ToActionResult(result);
        }

        /// <summary>Details of a user with roles and lock state</summary>
        [HttpGet("{userId}")]
        public async Task<ActionResult<GetUserDetailDto>> GetById(string userId, CancellationToken cancellationToken)
        {
            var result = await _userManagementService.GetById(userId, cancellationToken: cancellationToken);
            if (result == null)
            {
                return NotFound(new Response { Message = "کاربری با این مشخصات یافت نشد", SuccessFul = false });
            }
            return Ok(result);
        }

        /// <summary>Replace the user roles (User/Teacher/Admin)</summary>
        [HttpPut("Roles")]
        [ProducesResponseType(typeof(Response), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(Response), StatusCodes.Status401Unauthorized)]
        [ProducesResponseType(typeof(Response), StatusCodes.Status403Forbidden)]
        [ProducesResponseType(typeof(Response), StatusCodes.Status404NotFound)]
        [ProducesResponseType(typeof(Response), StatusCodes.Status409Conflict)]
        [ProducesResponseType(typeof(Response), StatusCodes.Status422UnprocessableEntity)]
        public async Task<ActionResult<Response>> UpdateRoles([FromBody] UpdateUserRolesDto dto, CancellationToken cancellationToken)
        {
            var result = await _userManagementService.UpdateRoles(dto, User.Identity.Name, cancellationToken: cancellationToken);
            return this.ToActionResult(result);
        }

        /// <summary>Lock or unlock the user account</summary>
        [HttpPut("ToggleLock/{userId}")]
        [ProducesResponseType(typeof(Response), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(Response), StatusCodes.Status401Unauthorized)]
        [ProducesResponseType(typeof(Response), StatusCodes.Status403Forbidden)]
        [ProducesResponseType(typeof(Response), StatusCodes.Status404NotFound)]
        [ProducesResponseType(typeof(Response), StatusCodes.Status409Conflict)]
        [ProducesResponseType(typeof(Response), StatusCodes.Status422UnprocessableEntity)]
        public async Task<ActionResult<Response>> ToggleLock(string userId, CancellationToken cancellationToken)
        {
            var result = await _userManagementService.ToggleLock(userId, User.Identity.Name, cancellationToken: cancellationToken);
            return this.ToActionResult(result);
        }

        [HttpDelete("{userId}")]
        [ProducesResponseType(typeof(Response), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(Response), StatusCodes.Status401Unauthorized)]
        [ProducesResponseType(typeof(Response), StatusCodes.Status403Forbidden)]
        [ProducesResponseType(typeof(Response), StatusCodes.Status404NotFound)]
        [ProducesResponseType(typeof(Response), StatusCodes.Status409Conflict)]
        public async Task<ActionResult<Response>> Delete(string userId, CancellationToken cancellationToken)
        {
            var result = await _userManagementService.Delete(userId, User.Identity.Name, cancellationToken: cancellationToken);
            return this.ToActionResult(result);
        }
    }
}
