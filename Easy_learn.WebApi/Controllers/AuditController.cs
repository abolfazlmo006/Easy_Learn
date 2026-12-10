using Easy_Learn.Application.DTOs.AdminDto;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Easy_learn.WebApi.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class AuditController : ControllerBase
    {
        private readonly IAuditService _auditService;

        public AuditController(IAuditService auditService)
        {
            _auditService = auditService;
        }

        /// <summary>
        /// Latest user action and error logs - admin only (paged version)
        /// </summary>
        [Authorize(Policy = PolicyNames.AdminOnly)]
        [HttpGet("Logs")]
        public async Task<ActionResult<PagedDto<AuditLogDto>>> Logs(
            [FromQuery] int page = 1,
            [FromQuery] int pageSize = 20,
            [FromQuery] string type = null,
            [FromQuery] string user = null,
            [FromQuery] int range = 0,
            [FromQuery] string q = null, CancellationToken cancellationToken = default)
        {
            return Ok(await _auditService.GetPagedLogs(page, pageSize, type, user, range, q, cancellationToken: cancellationToken));
        }

        /// <summary>Full details of a log record - admin only</summary>
        [Authorize(Policy = PolicyNames.AdminOnly)]
        [HttpGet("Log/{id}")]
        public async Task<ActionResult<AuditLogDto>> Log(long id, CancellationToken cancellationToken)
        {
            var log = await _auditService.GetLogById(id, cancellationToken: cancellationToken);
            if (log == null) return NotFound();
            return Ok(log);
        }

        /// <summary>Filtered audit logs exported as CSV - admin only</summary>
        [Authorize(Policy = PolicyNames.AdminOnly)]
        [HttpGet("Logs/Export")]
        public async Task<ActionResult> ExportLogs(
            [FromQuery] string type = null,
            [FromQuery] string user = null,
            [FromQuery] int range = 0,
            [FromQuery] string q = null, CancellationToken cancellationToken = default)
        {
            var csv = await _auditService.ExportCsv(type, user, range, q, cancellationToken: cancellationToken);
            return Content(csv, "text/csv; charset=utf-8");
        }

        /// <summary>
        /// Unknown error report from the UI - public (no JWT) so errors from signed-out users are logged too
        /// </summary>
        [AllowAnonymous]
        [HttpPost("ReportUiError")]
        public async Task<IActionResult> ReportUiError([FromBody] UiErrorReportDto dto, CancellationToken cancellationToken)
        {
            if (dto?.Url == null || dto.Message == null)
                return BadRequest();

            var details =
                "=== URL ===\n" + dto.Url +
                "\n\n=== StackTrace / Message ===\n" + dto.StackTrace;

            await _auditService.LogErrorAsync(
                source: "UI",
                description: $"{dto.Url} → {dto.Message}",
                details: details,
                userName: User?.Identity?.IsAuthenticated == true ? User.Identity.Name : "Anonymous",
                ipAddress: HttpContext.Connection.RemoteIpAddress?.ToString(),
                cancellationToken: cancellationToken);

            return Ok();
        }
    }

    public class UiErrorReportDto
    {
        public string Url { get; set; }
        public string Message { get; set; }
        public string StackTrace { get; set; }
    }
}
