using Easy_Learn.Application.DTOs.AnswerQuestionDto;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace Easy_learn.WebApi.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    [Authorize]
    public class AnswerQuestionController : ControllerBase
    {
        private readonly IAnswerQuestionService _answerQuestionService;
        public AnswerQuestionController(IAnswerQuestionService answerQuestionService)
        {
            _answerQuestionService = answerQuestionService;
        }

        [HttpGet("GetForUser")]
        public async Task<ActionResult<List<GetAnswerQuestionListDto>>> GetForUser()
        {
            var answers = await _answerQuestionService.GetAnswersForUser(User.Identity.Name, cancellationToken: HttpContext.RequestAborted);
            return Ok(answers);
        }

        [HttpPost]
        [ProducesResponseType(typeof(Response), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(Response), StatusCodes.Status401Unauthorized)]
        [ProducesResponseType(typeof(Response), StatusCodes.Status422UnprocessableEntity)]
        public async Task<ActionResult<Response>> Add([FromBody] CreateAnswerQuestionDto dto)
        {
            var result = await _answerQuestionService.Add(dto, User.Identity.Name, cancellationToken: HttpContext.RequestAborted);
            return this.ToActionResult(result);
        }

        [HttpPut]
        [ProducesResponseType(typeof(Response), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(Response), StatusCodes.Status401Unauthorized)]
        [ProducesResponseType(typeof(Response), StatusCodes.Status403Forbidden)]
        [ProducesResponseType(typeof(Response), StatusCodes.Status404NotFound)]
        [ProducesResponseType(typeof(Response), StatusCodes.Status422UnprocessableEntity)]
        public async Task<ActionResult<Response>> Update([FromBody] UpdateAnswerQuestionDto dto)
        {
            var result = await _answerQuestionService.Update(dto, cancellationToken: HttpContext.RequestAborted);
            return this.ToActionResult(result);
        }

        [HttpDelete("{Id:int}")]
        [ProducesResponseType(typeof(Response), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(Response), StatusCodes.Status401Unauthorized)]
        [ProducesResponseType(typeof(Response), StatusCodes.Status403Forbidden)]
        [ProducesResponseType(typeof(Response), StatusCodes.Status404NotFound)]
        public async Task<ActionResult<Response>> Delete(int Id)
        {
            var result = await _answerQuestionService.Delete(Id, cancellationToken: HttpContext.RequestAborted);
            if (result.SuccessFul)
            {
                return NoContent();
            }
            return this.ToActionResult(result);
        }
    }
}
