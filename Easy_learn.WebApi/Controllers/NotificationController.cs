using Easy_Learn.Application.DTOs.NotificationDto;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace Easy_learn.WebApi.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    [Authorize(Policy = PolicyNames.AuthenticatedUser)]
    public class NotificationController : ControllerBase
    {
        private readonly INotificationService _notificationService;

        public NotificationController(INotificationService notificationService)
        {
            _notificationService = notificationService;
        }

        [HttpGet("GetByUser")]
        public async Task<ActionResult<List<GetNotificationDto>>> GetByUser(CancellationToken cancellationToken)
        {
            var result = await _notificationService.GetByUser(User.Identity.Name, cancellationToken: cancellationToken);
            return Ok(result);
        }

        [HttpPut("{id:int}/Read")]
        [ProducesResponseType(StatusCodes.Status204NoContent)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public async Task<ActionResult> MarkAsRead(int id, CancellationToken cancellationToken)
        {
            var updated = await _notificationService.MarkAsRead(User.Identity.Name, id, cancellationToken);
            return updated ? NoContent() : NotFound();
        }

        [HttpPut("ReadAll")]
        [ProducesResponseType(StatusCodes.Status204NoContent)]
        public async Task<ActionResult> MarkAllAsRead(CancellationToken cancellationToken)
        {
            await _notificationService.MarkAllAsRead(User.Identity.Name, cancellationToken);
            return NoContent();
        }

        [HttpDelete("{id:int}")]
        [ProducesResponseType(StatusCodes.Status204NoContent)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public async Task<ActionResult> DeleteForUser(int id, CancellationToken cancellationToken)
        {
            var deleted = await _notificationService.DeleteForUser(User.Identity.Name, id, cancellationToken);
            return deleted ? NoContent() : NotFound();
        }

        [HttpDelete("DeleteAllForUser")]
        public async Task<ActionResult> DeleteAllForUser(CancellationToken cancellationToken)
        {
            await _notificationService.DeleteAllForUser(User.Identity.Name, cancellationToken: cancellationToken);
            return NoContent();
        }
    }
}
