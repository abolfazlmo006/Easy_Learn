using Easy_Learn.Application.Contracts.Services;
using Easy_Learn.Application.DTOs.AdminDto;
using Easy_Learn.Application.DTOs.NotificationDto;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace Easy_learn.WebApi.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    [Authorize(Policy = PolicyNames.AdminOnly)]
    public class AdminController : ControllerBase
    {
        private readonly IAdminDashboardService _dashboardService;
        private readonly IAdminOrderService _orderService;
        private readonly IAdminCourseService _courseService;
        private readonly IAdminQuestionService _questionService;
        private readonly INotificationService _notificationService;
        private readonly IAuditService _auditService;

        public AdminController(
            IAdminDashboardService dashboardService,
            IAdminOrderService orderService,
            IAdminCourseService courseService,
            IAdminQuestionService questionService,
            INotificationService notificationService,
            IAuditService auditService)
        {
            _dashboardService = dashboardService;
            _orderService = orderService;
            _courseService = courseService;
            _questionService = questionService;
            _notificationService = notificationService;
            _auditService = auditService;
        }

        [HttpGet("Dashboard")]
        public async Task<ActionResult<AdminDashboardDto>> Dashboard(CancellationToken cancellationToken)
        {
            return Ok(await _dashboardService.GetDashboardAsync(cancellationToken: cancellationToken));
        }

        /// <summary>Order list filtered by user, status and date range</summary>
        [HttpGet("Orders")]
        public async Task<ActionResult<PagedDto<AdminOrderListDto>>> Orders(
            [FromQuery] int page = 1,
            [FromQuery] int pageSize = 10,
            [FromQuery] string search = null,
            [FromQuery] string status = null,
            [FromQuery] DateTime? fromDate = null,
            [FromQuery] DateTime? toDate = null, CancellationToken cancellationToken = default)
        {
            var result = await _orderService.GetPaged(page, pageSize, search, status, fromDate, toDate, cancellationToken: cancellationToken);
            return Ok(result);
        }

        /// <summary>Courses with moderation filters</summary>
        [HttpGet("Courses")]
        public async Task<ActionResult<PagedDto<AdminCourseListDto>>> Courses(
            [FromQuery] int page = 1,
            [FromQuery] int pageSize = 10,
            [FromQuery] string search = null,
            [FromQuery] string status = null, CancellationToken cancellationToken = default)
        {
            return Ok(await _courseService.GetPaged(page, pageSize, search, status, cancellationToken: cancellationToken));
        }

        /// <summary>Reject a course with a reason</summary>
        [HttpPost("Course/{id:int}/Reject")]
        [ProducesResponseType(typeof(Response), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(Response), StatusCodes.Status422UnprocessableEntity)]
        [ProducesResponseType(typeof(Response), StatusCodes.Status401Unauthorized)]
        [ProducesResponseType(typeof(Response), StatusCodes.Status403Forbidden)]
        [ProducesResponseType(typeof(Response), StatusCodes.Status404NotFound)]
        public async Task<ActionResult<Response>> RejectCourse(int id, [FromQuery] string reason, CancellationToken cancellationToken)
        {
            if (string.IsNullOrWhiteSpace(reason) || reason.Trim().Length < 5)
            {
                return this.ToActionResult(new Response
                {
                    SuccessFul = false,
                    ErrorType = ResponseErrorType.Validation,
                    Message = "دلیل رد باید حداقل ۵ نویسه باشد"
                });
            }

            return this.ToActionResult(await _courseService.Reject(id, reason.Trim(), User.Identity.Name, cancellationToken: cancellationToken));
        }

        /// <summary>Questions with paging and search</summary>
        [HttpGet("Questions")]
        public async Task<ActionResult<PagedDto<AdminQuestionListDto>>> Questions(
            [FromQuery] int page = 1,
            [FromQuery] int pageSize = 10,
            [FromQuery] string search = null, CancellationToken cancellationToken = default)
        {
            return Ok(await _questionService.GetPaged(page, pageSize, search, cancellationToken: cancellationToken));
        }

        /// <summary>Delete a question and all of its answers</summary>
        [HttpDelete("Question/{id:int}")]
        [ProducesResponseType(typeof(Response), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(Response), StatusCodes.Status401Unauthorized)]
        [ProducesResponseType(typeof(Response), StatusCodes.Status403Forbidden)]
        [ProducesResponseType(typeof(Response), StatusCodes.Status404NotFound)]
        public async Task<ActionResult<Response>> DeleteQuestion(int id, CancellationToken cancellationToken)
        {
            return this.ToActionResult(await _questionService.DeleteQuestion(id, User.Identity.Name, cancellationToken: cancellationToken));
        }

        /// <summary>Delete a single answer</summary>
        [HttpDelete("Answer/{id:int}")]
        [ProducesResponseType(typeof(Response), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(Response), StatusCodes.Status401Unauthorized)]
        [ProducesResponseType(typeof(Response), StatusCodes.Status403Forbidden)]
        [ProducesResponseType(typeof(Response), StatusCodes.Status404NotFound)]
        public async Task<ActionResult<Response>> DeleteAnswer(int id, CancellationToken cancellationToken)
        {
            return this.ToActionResult(await _questionService.DeleteAnswer(id, User.Identity.Name, cancellationToken: cancellationToken));
        }

        /// <summary>Order report exported as CSV with the same filters</summary>
        [HttpGet("Orders/Export")]
        public async Task<ActionResult> ExportOrders(
            [FromQuery] string search = null,
            [FromQuery] string status = null,
            [FromQuery] DateTime? fromDate = null,
            [FromQuery] DateTime? toDate = null, CancellationToken cancellationToken = default)
        {
            var csv = await _orderService.ExportCsv(search, status, fromDate, toDate, cancellationToken: cancellationToken);
            return Content(csv, "text/csv; charset=utf-8");
        }

        /// <summary>Details of an order with its items</summary>
        [HttpGet("Order/{id:int}")]
        public async Task<ActionResult<AdminOrderDetailDto>> Order(int id, CancellationToken cancellationToken)
        {
            var order = await _orderService.GetById(id, cancellationToken: cancellationToken);
            if (order == null)
            {
                return NotFound();
            }
            return Ok(order);
        }

        /// <summary>Send a notification to all users or to one role</summary>
        [HttpPost("Notification/Broadcast")]
        public async Task<ActionResult<Response>> Broadcast([FromBody] BroadcastNotificationDto dto, CancellationToken cancellationToken)
        {
            var count = await _notificationService.Broadcast(dto.Title, dto.Message, dto.Audience, cancellationToken: cancellationToken);

            await _auditService.LogAsync(
                User.Identity.Name,
                "Notification-Broadcast",
                $"audience={dto.Audience}, count={count}",
                HttpContext.Connection.RemoteIpAddress?.ToString(),
                cancellationToken: cancellationToken);

            return Ok(new Response
            {
                SuccessFul = true,
                Message = $"اعلان برای {count} کاربر ارسال شد",
                Data = count.ToString()
            });
        }
    }
}
