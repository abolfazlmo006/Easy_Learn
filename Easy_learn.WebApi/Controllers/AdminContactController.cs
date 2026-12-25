using Easy_Learn.Application.DTOs.ContactDto;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace Easy_learn.WebApi.Controllers
{
    [Route("api/Admin/Contacts")]
    [ApiController]
    [Authorize(Policy = PolicyNames.AdminOnly)]
    public class AdminContactController : ControllerBase
    {
        private readonly IContactMessageService _contactService;

        public AdminContactController(IContactMessageService contactService)
        {
            _contactService = contactService;
        }

        [HttpGet]
        [ProducesResponseType(typeof(PagedDto<ContactMessageListDto>), StatusCodes.Status200OK)]
        public async Task<ActionResult<PagedDto<ContactMessageListDto>>> GetAll(
            [FromQuery] int page = 1,
            [FromQuery] int pageSize = 10,
            [FromQuery] string? search = null,
            [FromQuery] string? status = null,
            CancellationToken cancellationToken = default)
        {
            var result = await _contactService.GetPagedAsync(page, pageSize, search, status, cancellationToken);
            return Ok(result);
        }

        [HttpGet("{id:int}")]
        [ProducesResponseType(typeof(ContactMessageDetailDto), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public async Task<ActionResult<ContactMessageDetailDto>> GetById(
            int id,
            CancellationToken cancellationToken)
        {
            var detail = await _contactService.GetByIdAsync(id, cancellationToken);
            if (detail == null)
            {
                return NotFound(new Response
                {
                    SuccessFul = false,
                    ErrorType = ResponseErrorType.NotFound,
                    Message = "پیام تماس مورد نظر یافت نشد."
                });
            }

            return Ok(detail);
        }

        [HttpPut("{id:int}/Status")]
        [ProducesResponseType(typeof(Response), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(Response), StatusCodes.Status404NotFound)]
        [ProducesResponseType(typeof(Response), StatusCodes.Status422UnprocessableEntity)]
        public async Task<ActionResult<Response>> UpdateStatus(
            int id,
            [FromBody] UpdateContactStatusDto dto,
            CancellationToken cancellationToken)
        {
            if (!ContactMessageStatusExtensions.TryParseFilter(dto.Status, out var status))
            {
                return this.ToActionResult(new Response
                {
                    SuccessFul = false,
                    ErrorType = ResponseErrorType.Validation,
                    Message = "وضعیت انتخاب‌شده معتبر نیست."
                });
            }

            var response = await _contactService.UpdateStatusAsync(id, status, cancellationToken);
            return this.ToActionResult(response);
        }

        [HttpPost("{id:int}/Reply")]
        [ProducesResponseType(typeof(Response), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(Response), StatusCodes.Status404NotFound)]
        [ProducesResponseType(typeof(Response), StatusCodes.Status422UnprocessableEntity)]
        [ProducesResponseType(typeof(Response), StatusCodes.Status500InternalServerError)]
        public async Task<ActionResult<Response>> Reply(
            int id,
            [FromBody] ReplyContactMessageDto dto,
            CancellationToken cancellationToken)
        {
            var response = await _contactService.ReplyAsync(id, dto, cancellationToken);
            return this.ToActionResult(response);
        }

        [HttpDelete("{id:int}")]
        [ProducesResponseType(typeof(Response), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(Response), StatusCodes.Status404NotFound)]
        public async Task<ActionResult<Response>> Delete(
            int id,
            CancellationToken cancellationToken)
        {
            var response = await _contactService.DeleteAsync(id, cancellationToken);
            return this.ToActionResult(response);
        }
    }
}
