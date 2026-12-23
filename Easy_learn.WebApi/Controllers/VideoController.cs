using Easy_Learn.Application.DTOs.VideoDto;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

// For more information on enabling Web API for empty projects, visit https://go.microsoft.com/fwlink/?LinkID=397860

namespace Easy_learn.WebApi.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class VideoController : ControllerBase
    {
        private readonly IVideoService _videoService;

        public VideoController(IVideoService videoService)
        {
            _videoService = videoService;
        }

        // GET api/<VideoController>/5
        [HttpGet("GetByCourse/{CourseId}")]
        public async Task<ActionResult<List<VideosDto>>> GetByCourse(int CourseId, CancellationToken cancellationToken)
        {
            var includePending = User?.Identity?.IsAuthenticated == true
                && (User.IsInRole(RoleNames.Teacher) || User.IsInRole(RoleNames.Admin));
            var result = await _videoService.GetByCourse(CourseId, includePending, cancellationToken: cancellationToken);
            return Ok(result);
        }

        // POST api/<VideoController>
        [HttpPost("{CourseId}")]
        [Authorize(Policy = PolicyNames.TeacherOrAdmin)]
        [ProducesResponseType(typeof(Response), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(Response), StatusCodes.Status401Unauthorized)]
        [ProducesResponseType(typeof(Response), StatusCodes.Status403Forbidden)]
        [ProducesResponseType(typeof(Response), StatusCodes.Status404NotFound)]
        [ProducesResponseType(typeof(Response), StatusCodes.Status422UnprocessableEntity)]
        public async Task<ActionResult<Response>> Post([FromBody] CreateVideoDto dto, int CourseId, CancellationToken cancellationToken)
        {
            var result = await _videoService.Add(dto, CourseId, cancellationToken: cancellationToken);

            return this.ToActionResult(result);
        }

        // PUT api/<VideoController>/5
        [HttpPut("{Id}")]
        [Authorize(Policy = PolicyNames.TeacherOrAdmin)]
        [ProducesResponseType(typeof(Response), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(Response), StatusCodes.Status401Unauthorized)]
        [ProducesResponseType(typeof(Response), StatusCodes.Status403Forbidden)]
        [ProducesResponseType(typeof(Response), StatusCodes.Status404NotFound)]
        [ProducesResponseType(typeof(Response), StatusCodes.Status422UnprocessableEntity)]
        public async Task<ActionResult<Response>> Put(int Id, [FromBody] CreateVideoDto dto, CancellationToken cancellationToken)
        {
            var result = await _videoService.Update(dto, Id, cancellationToken: cancellationToken);

            return this.ToActionResult(result);
        }

        // DELETE api/<VideoController>/5
        [HttpDelete("{Id}")]
        [Authorize(Policy = PolicyNames.TeacherOrAdmin)]
        [ProducesResponseType(typeof(Response), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(Response), StatusCodes.Status401Unauthorized)]
        [ProducesResponseType(typeof(Response), StatusCodes.Status403Forbidden)]
        [ProducesResponseType(typeof(Response), StatusCodes.Status404NotFound)]
        public async Task<ActionResult<Response>> Delete(int Id, CancellationToken cancellationToken)
        {
            var result = await _videoService.Delete(Id, cancellationToken: cancellationToken);

            return this.ToActionResult(result);
        }

        [HttpGet("GetByAdmin")]
        [Authorize(Policy = PolicyNames.AdminOnly)]
        public async Task<ActionResult<List<VideosDto>>> GetByAdmin(CancellationToken cancellationToken)
        {
            var result = await _videoService.GetByAdmin(cancellationToken: cancellationToken);

            return Ok(result);
        }

        [HttpGet("Verify/{Id}")]
        [Authorize(Policy = PolicyNames.AdminOnly)]
        public async Task Verify(int Id, CancellationToken cancellationToken)
        {
            await _videoService.Verify(Id, cancellationToken: cancellationToken);
        }
    }
}
