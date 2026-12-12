using Easy_Learn.Application.DTOs.QuestionCourseDto;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace Easy_learn.WebApi.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class QuestionCourseController : ControllerBase
    {
        private readonly IQuestionCourseService _questionCourseService;

        public QuestionCourseController(IQuestionCourseService questionCourseService)
        {
            _questionCourseService = questionCourseService;
        }

        [HttpGet("GetForCourse/{CourseId}")]
        public async Task<ActionResult<PagedDto<GetQuestionCourseListDto>>> GetForCourse(
            int CourseId,
            [FromQuery] int page = 1,
            [FromQuery] int pageSize = 20,
            CancellationToken cancellationToken = default)
        {
            var questions = await _questionCourseService.GetQuestionsForCourse(CourseId, page, pageSize, cancellationToken: cancellationToken);
            return Ok(questions);
        }

        [Authorize]
        [HttpGet("GetForUser")]
        public async Task<ActionResult<List<GetQuestionCourseListDto>>> GetForUser(CancellationToken cancellationToken)
        {
            var questions = await _questionCourseService.GetQuestionsForUser(User.Identity.Name, cancellationToken: cancellationToken);
            return Ok(questions);
        }

        [HttpGet("{Id}")]
        public async Task<ActionResult<GetQuestionCourseDetailDto>> Get(int Id, CancellationToken cancellationToken)
        {
            var question = await _questionCourseService.GetQuestionDetail(Id, cancellationToken: cancellationToken);
            if (question == null)
            {
                return NotFound();
            }
            return Ok(question);
        }

        [HttpDelete("{Id}")]
        [Authorize]
        public async Task<ActionResult> Delete(int Id, CancellationToken cancellationToken)
        {
            await _questionCourseService.Delete(Id, User.Identity.Name, cancellationToken: cancellationToken);
            return NoContent();
        }

        [HttpPost]
        [Authorize]
        [ProducesResponseType(typeof(Response), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(Response), StatusCodes.Status401Unauthorized)]
        [ProducesResponseType(typeof(Response), StatusCodes.Status422UnprocessableEntity)]
        public async Task<ActionResult<Response>> Post([FromBody] CreateQuestionCourseDto dto, CancellationToken cancellationToken)
        {
            var result = await _questionCourseService.Add(dto, User.Identity.Name, cancellationToken: cancellationToken);
            return this.ToActionResult(result);
        }

        [HttpPut]
        [Authorize]
        [ProducesResponseType(typeof(Response), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(Response), StatusCodes.Status401Unauthorized)]
        [ProducesResponseType(typeof(Response), StatusCodes.Status404NotFound)]
        [ProducesResponseType(typeof(Response), StatusCodes.Status422UnprocessableEntity)]
        public async Task<ActionResult<Response>> Put([FromBody] UpdateQuestionCourseDto dto, CancellationToken cancellationToken)
        {
            var result = await _questionCourseService.Update(dto, cancellationToken: cancellationToken);
            return this.ToActionResult(result);
        }
    }
}
