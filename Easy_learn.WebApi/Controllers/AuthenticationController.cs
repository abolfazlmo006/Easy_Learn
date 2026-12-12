using Easy_learn.WebApi.RateLimiting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace Easy_learn.WebApi.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    [EnableRateLimiting(RateLimitingExtensions.AuthPolicy)]
    public class AuthenticationController : ControllerBase
    {
        private readonly IUserService _userService;

        public AuthenticationController(IUserService userService)
        {
            _userService = userService;
        }

        [HttpPost("Register")]
        [ProducesResponseType(typeof(Response), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(Response), StatusCodes.Status409Conflict)]
        [ProducesResponseType(typeof(Response), StatusCodes.Status422UnprocessableEntity)]
        public async Task<ActionResult<Response>> Register(RegisterDto dto, CancellationToken cancellationToken)
        {
            var result = await _userService.Register(dto, cancellationToken: cancellationToken);
            return this.ToActionResult(result);
        }

        [HttpPost("Login")]
        [ProducesResponseType(typeof(LoginResponse), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(Response), StatusCodes.Status401Unauthorized)]
        [ProducesResponseType(typeof(Response), StatusCodes.Status403Forbidden)]
        public async Task<ActionResult<LoginResponse>> Login(LoginDto dto, CancellationToken cancellationToken)
        {
            var result = await _userService.Login(dto, cancellationToken: cancellationToken);
            return this.ToActionResult(result);
        }

        [HttpPost("Refresh")]
        [ProducesResponseType(typeof(LoginResponse), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(Response), StatusCodes.Status401Unauthorized)]
        public async Task<ActionResult<LoginResponse>> Refresh(RefreshTokenDto dto, CancellationToken cancellationToken)
        {
            var result = await _userService.Refresh(dto.RefreshToken, cancellationToken);
            return this.ToActionResult(result);
        }

        [HttpPost("Revoke")]
        [ProducesResponseType(typeof(Response), StatusCodes.Status200OK)]
        public async Task<ActionResult<Response>> Revoke(RefreshTokenDto dto, CancellationToken cancellationToken)
        {
            var result = await _userService.Revoke(dto.RefreshToken, cancellationToken);
            return this.ToActionResult(result);
        }

        [HttpPut("ConfirmEmail")]
        [ProducesResponseType(typeof(Response), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(Response), StatusCodes.Status404NotFound)]
        [ProducesResponseType(typeof(Response), StatusCodes.Status422UnprocessableEntity)]
        public async Task<ActionResult<Response>> ConfirmEmail([FromBody] ConfirmEmailDto dto, CancellationToken cancellationToken)
        {
            var result = await _userService.ConfirmEmail(dto.UserName, dto.Token, cancellationToken: cancellationToken);
            return this.ToActionResult(result);
        }
    }
}
