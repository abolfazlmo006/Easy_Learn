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
        public async Task<ActionResult<List<GetAnswerQuestionListDto>>> GetForUser(CancellationToken cancellationToken)
        {
            var answers = await _answerQuestionService.GetAnswersForUser(User.Identity.Name, cancellationToken: cancellationToken);
            return Ok(answers);
        }

        [HttpPost]
        [ProducesResponseType(typeof(Response), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(Response), StatusCodes.Status401Unauthorized)]
        [ProducesResponseType(typeof(Response), StatusCodes.Status422UnprocessableEntity)]
        public async Task<ActionResult<Response>> Add([FromBody] CreateAnswerQuestionDto dto, CancellationToken cancellationToken)
        {
            var result = await _answerQuestionService.Add(dto, User.Identity.Name, cancellationToken: cancellationToken);
            return this.ToActionResult(result);
        }

        [HttpPut]
        [ProducesResponseType(typeof(Response), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(Response), StatusCodes.Status401Unauthorized)]
        [ProducesResponseType(typeof(Response), StatusCodes.Status403Forbidden)]
        [ProducesResponseType(typeof(Response), StatusCodes.Status404NotFound)]
        [ProducesResponseType(typeof(Response), StatusCodes.Status422UnprocessableEntity)]
        public async Task<ActionResult<Response>> Update([FromBody] UpdateAnswerQuestionDto dto, CancellationToken cancellationToken)
        {
            var result = await _answerQuestionService.Update(dto, cancellationToken: cancellationToken);
            return this.ToActionResult(result);
        }

        [HttpDelete("{Id:int}")]
        [ProducesResponseType(typeof(Response), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(Response), StatusCodes.Status401Unauthorized)]
        [ProducesResponseType(typeof(Response), StatusCodes.Status403Forbidden)]
        [ProducesResponseType(typeof(Response), StatusCodes.Status404NotFound)]
        public async Task<ActionResult<Response>> Delete(int Id, CancellationToken cancellationToken)
        {
            var result = await _answerQuestionService.Delete(Id, cancellationToken: cancellationToken);
            if (result.SuccessFul)
            {
                return NoContent();
            }
            return this.ToActionResult(result);
        }
    }
}
