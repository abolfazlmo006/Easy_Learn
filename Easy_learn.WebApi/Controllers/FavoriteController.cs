using Easy_Learn.Application.DTOs.CourseDto;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace Easy_learn.WebApi.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    [Authorize]
    public class FavoriteController : ControllerBase
    {
        private readonly IFavoriteService _favoriteService;

        public FavoriteController(IFavoriteService favoriteService)
        {
            _favoriteService = favoriteService;
        }

        [HttpGet("GetByUser")]
        public async Task<ActionResult<List<string>>> GetByUser(CancellationToken cancellationToken)
        {
            var result = await _favoriteService.GetByUser(User.Identity.Name, cancellationToken: cancellationToken);
            return result;
        }

        [HttpGet("Courses")]
        [ProducesResponseType(typeof(List<CourseListDto>), StatusCodes.Status200OK)]
        public async Task<ActionResult<List<CourseListDto>>> GetCourses(CancellationToken cancellationToken)
        {
            var result = await _favoriteService.GetCoursesByUser(User.Identity.Name, cancellationToken);
            return Ok(result);
        }

        [HttpPost("{CourseId}")]
        [ProducesResponseType(typeof(Response), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(Response), StatusCodes.Status401Unauthorized)]
        public async Task<ActionResult<Response>> Add(int CourseId, CancellationToken cancellationToken)
        {
            var result = await _favoriteService.Add(CourseId, User.Identity.Name, cancellationToken: cancellationToken);
            return this.ToActionResult(result);
        }

        [HttpDelete("{CourseId}")]
        public async Task<ActionResult> Delete(int CourseId, CancellationToken cancellationToken)
        {
            await _favoriteService.Delete(CourseId, User.Identity.Name, cancellationToken: cancellationToken);
            return NoContent();
        }
    }
}
