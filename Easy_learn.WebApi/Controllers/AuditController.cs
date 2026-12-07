using Easy_Learn.Data.Entities;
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
        /// آخرین لاگ‌های کاربری و خطاها — فقط ادمین (نسخه صفحه‌بندی‌شده)
        /// </summary>
        [Authorize(Roles = "Admin")]
        [HttpGet("Logs")]
        public async Task<ActionResult<PagedDto<AuditLogEntity>>> Logs(
            [FromQuery] int page = 1,
            [FromQuery] int pageSize = 20,
            [FromQuery] string type = null,
            [FromQuery] string user = null,
            [FromQuery] int range = 0,
            [FromQuery] string q = null)
        {
            return Ok(await _auditService.GetPagedLogs(page, pageSize, type, user, range, q));
        }

        /// <summary>جزییات کامل یک رکورد لاگ — فقط ادمین</summary>
        [Authorize(Roles = "Admin")]
        [HttpGet("Log/{id}")]
        public async Task<ActionResult<AuditLogEntity>> Log(long id)
        {
            var log = await _auditService.GetLogById(id);
            if (log == null) return NotFound();
            return Ok(log);
        }

        /// <summary>
        /// گزارش خطای ناشناخته از سمت UI — عمومی (بدون JWT) تا خطاهای کاربران لاگین‌نکرده هم ثبت شود
        /// </summary>
        [AllowAnonymous]
        [HttpPost("ReportUiError")]
        public async Task<IActionResult> ReportUiError([FromBody] UiErrorReportDto dto)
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
                ipAddress: HttpContext.Connection.RemoteIpAddress?.ToString());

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
