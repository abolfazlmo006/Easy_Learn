using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace Easy_learn.WebApi.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class UserController : ControllerBase
    {
        private readonly IUserService _userService;

        public UserController(IUserService userService)
        {
            _userService = userService;
        }
        [HttpGet("ForgotPassword/{Email}")]
        [ProducesResponseType(typeof(Response), StatusCodes.Status200OK)]
        public async Task<ActionResult<Response>> ForgotPassword(string Email)
        {
            var result = await _userService.ForgotPassword(Email, cancellationToken: HttpContext.RequestAborted);
            return this.ToActionResult(result);
        }
        [HttpPost("ResetPassword")]
        [ProducesResponseType(typeof(Response), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(Response), StatusCodes.Status404NotFound)]
        [ProducesResponseType(typeof(Response), StatusCodes.Status422UnprocessableEntity)]
        public async Task<ActionResult<Response>> ResetPassword([FromBody] ResetPasswordDto dto)
        {
            var result = await _userService.ResetPassword(dto, cancellationToken: HttpContext.RequestAborted);
            return this.ToActionResult(result);
        }

        [Authorize(Policy = PolicyNames.AuthenticatedUser)]
        [HttpPut("ChangePassword")]
        [ProducesResponseType(typeof(Response), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(Response), StatusCodes.Status401Unauthorized)]
        [ProducesResponseType(typeof(Response), StatusCodes.Status409Conflict)]
        [ProducesResponseType(typeof(Response), StatusCodes.Status422UnprocessableEntity)]
        public async Task<ActionResult<Response>> ChangePassword(ChangePasswordDto dto)
        {
            var result = await _userService.ChangePassword(dto, User.Identity.Name, cancellationToken: HttpContext.RequestAborted);
            // 409 on an Identity concurrency failure, 400 on correctable errors.
            return this.ToActionResult(result);
        }
        [Authorize(Policy = PolicyNames.AuthenticatedUser)]
        [HttpGet("Profile")]
        public async Task<ActionResult<ProfileUserDto>> Profile()
        {
            var result = await _userService.GetProfile(User.Identity.Name, cancellationToken: HttpContext.RequestAborted);
            return Ok(result);
        }
    }
}
