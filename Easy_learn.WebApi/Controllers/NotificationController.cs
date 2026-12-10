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

        [HttpDelete("DeleteAllForUser")]
        public async Task<ActionResult> DeleteAllForUser(CancellationToken cancellationToken)
        {
            await _notificationService.DeleteAllForUser(User.Identity.Name, cancellationToken: cancellationToken);
            return NoContent();
        }
    }
}
