using Easy_Learn.Application.DTOs.TeacherDto;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;

namespace Easy_learn.WebApi.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    [Authorize]
    public class TeacherController : ControllerBase
    {
        private readonly ITeacherService _service;
        private readonly UserManager<UserEntity> _userManager;
        private readonly ITeacherDashboardService _dashboardService;
        public TeacherController(ITeacherService service, UserManager<UserEntity> userManager, ITeacherDashboardService dashboardService)
        {
            _service = service;
            _userManager = userManager;
            _dashboardService = dashboardService;
        }

        /// <summary>Aggregated statistics for the teacher dashboard</summary>
        [HttpGet("Dashboard")]
        [Authorize(Policy = PolicyNames.TeacherOnly)]
        public async Task<ActionResult<TeacherDashboardDto>> Dashboard(CancellationToken cancellationToken)
        {
            return Ok(await _dashboardService.GetDashboardAsync(User.Identity.Name, cancellationToken: cancellationToken));
        }

        /// <summary>Details of one of the teacher's own courses</summary>
        [HttpGet("CourseDetail/{id:int}")]
        [Authorize(Policy = PolicyNames.TeacherOnly)]
        public async Task<ActionResult<TeacherCourseDetailDto>> CourseDetail(int id, CancellationToken cancellationToken)
        {
            var result = await _dashboardService.GetCourseDetailAsync(id, User.Identity.Name, cancellationToken: cancellationToken);
            if (result == null)
            {
                return NotFound();
            }
            return Ok(result);
        }

        /// <summary>Question inbox for the teacher's courses</summary>
        [HttpGet("Questions")]
        [Authorize(Policy = PolicyNames.TeacherOnly)]
        public async Task<ActionResult<PagedDto<TeacherQuestionDto>>> Questions(
            [FromQuery] int page = 1, [FromQuery] int pageSize = 10, CancellationToken cancellationToken = default)
        {
            return Ok(await _dashboardService.GetQuestionsAsync(User.Identity.Name, page, pageSize, cancellationToken: cancellationToken));
        }

        /// <summary>Comments on the teacher's courses</summary>
        [HttpGet("Comments")]
        [Authorize(Policy = PolicyNames.TeacherOnly)]
        public async Task<ActionResult<PagedDto<TeacherCommentDto>>> Comments(
            [FromQuery] int page = 1, [FromQuery] int pageSize = 10, CancellationToken cancellationToken = default)
        {
            return Ok(await _dashboardService.GetCommentsAsync(User.Identity.Name, page, pageSize, cancellationToken: cancellationToken));
        }

        /// <summary>Sales and revenue of the teacher's courses</summary>
        [HttpGet("Sales")]
        [Authorize(Policy = PolicyNames.TeacherOnly)]
        public async Task<ActionResult<TeacherSalesDto>> Sales(
            [FromQuery] int page = 1, [FromQuery] int pageSize = 10, CancellationToken cancellationToken = default)
        {
            return Ok(await _dashboardService.GetSalesAsync(User.Identity.Name, page, pageSize, cancellationToken: cancellationToken));
        }

        [HttpPost("RequestForTeacher")]
        [Authorize(Policy = PolicyNames.AuthenticatedUser)]
        [ProducesResponseType(typeof(Response), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(Response), StatusCodes.Status401Unauthorized)]
        [ProducesResponseType(typeof(Response), StatusCodes.Status403Forbidden)]
        [ProducesResponseType(typeof(Response), StatusCodes.Status422UnprocessableEntity)]
        public async Task<ActionResult<Response>> RequestForTeacher(RequestForTeacherDto dto, CancellationToken cancellationToken)
        {
            var user = await _userManager.FindByNameAsync(User.Identity.Name);
            var Roles = await _userManager.GetRolesAsync(user);
            if (Roles.Count == 1)
            {
                var result = await _service.RequestForTeacher(dto, User.Identity.Name, cancellationToken: cancellationToken);
                return this.ToActionResult(result);
            }
            return Forbid();
        }

        [HttpPost("VerifyRequestForTeacher/{RequestForTeacher_Id}")]
        [Authorize(Policy = PolicyNames.AdminOnly)]
        public async Task<ActionResult> VerifyRequestForTeacher(int RequestForTeacher_Id, CancellationToken cancellationToken)
        {
            await _service.VerifyRequestForTeacher(RequestForTeacher_Id, cancellationToken: cancellationToken);

            return NoContent();
        }

        [HttpPost("RejectRequestForTeacher/{RequestForTeacher_Id}")]
        [Authorize(Policy = PolicyNames.AdminOnly)]
        [ProducesResponseType(typeof(Response), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(Response), StatusCodes.Status422UnprocessableEntity)]
        [ProducesResponseType(typeof(Response), StatusCodes.Status401Unauthorized)]
        [ProducesResponseType(typeof(Response), StatusCodes.Status403Forbidden)]
        [ProducesResponseType(typeof(Response), StatusCodes.Status404NotFound)]
        public async Task<ActionResult<Response>> RejectRequestForTeacher(int RequestForTeacher_Id, [FromQuery] string reason, CancellationToken cancellationToken)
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

            var result = await _service.RejectRequestForTeacher(RequestForTeacher_Id, reason.Trim(), cancellationToken: cancellationToken);
            return this.ToActionResult(result);
        }

        [HttpGet("GetRequestForTeacher")]
        [Authorize(Policy = PolicyNames.AdminOnly)]
        public async Task<ActionResult<List<GetRequestForTeacherDto>>> GetRequestForTeacher(CancellationToken cancellationToken)
        {
            var result = await _service.GetRequestForTeacher(cancellationToken: cancellationToken);
            return Ok(result);
        }
    }
}
