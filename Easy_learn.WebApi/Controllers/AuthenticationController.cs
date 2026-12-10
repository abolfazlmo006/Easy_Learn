using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace Easy_learn.WebApi.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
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
        public async Task<ActionResult<Response>> Register(RegisterDto dto)
        {
            var result = await _userService.Register(dto, cancellationToken: HttpContext.RequestAborted);
            return this.ToActionResult(result);
        }

        [HttpPost("Login")]
        [ProducesResponseType(typeof(LoginResponse), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(Response), StatusCodes.Status401Unauthorized)]
        [ProducesResponseType(typeof(Response), StatusCodes.Status403Forbidden)]
        public async Task<ActionResult<LoginResponse>> Login(LoginDto dto)
        {
            var result = await _userService.Login(dto, cancellationToken: HttpContext.RequestAborted);
            return this.ToActionResult(result);
        }

        [HttpPut("ConfirmEmail")]
        [ProducesResponseType(typeof(Response), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(Response), StatusCodes.Status404NotFound)]
        [ProducesResponseType(typeof(Response), StatusCodes.Status422UnprocessableEntity)]
        public async Task<ActionResult<Response>> ConfirmEmail([FromBody] ConfirmEmailDto dto)
        {
            var result = await _userService.ConfirmEmail(dto.UserName, dto.Token, cancellationToken: HttpContext.RequestAborted);
            return this.ToActionResult(result);
        }
    }
}
