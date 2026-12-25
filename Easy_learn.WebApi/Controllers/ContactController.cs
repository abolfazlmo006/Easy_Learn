using Easy_Learn.Application.DTOs.ContactDto;
using Easy_learn.WebApi.RateLimiting;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace Easy_learn.WebApi.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class ContactController : ControllerBase
    {
        private readonly IContactMessageService _contactService;

        public ContactController(IContactMessageService contactService)
        {
            _contactService = contactService;
        }

        [AllowAnonymous]
        [EnableRateLimiting(RateLimitingExtensions.ContactPolicy)]
        [HttpPost]
        [ProducesResponseType(typeof(Response), StatusCodes.Status201Created)]
        [ProducesResponseType(typeof(Response), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(Response), StatusCodes.Status422UnprocessableEntity)]
        [ProducesResponseType(StatusCodes.Status429TooManyRequests)]
        public async Task<ActionResult<Response>> Submit(
            [FromBody] CreateContactMessageDto dto,
            CancellationToken cancellationToken)
        {
            var response = await _contactService.SubmitAsync(dto, cancellationToken);
            if (response.Data == "ignored")
            {
                return Ok(response);
            }

            return this.ToActionResult(response, StatusCodes.Status201Created);
        }
    }
}
