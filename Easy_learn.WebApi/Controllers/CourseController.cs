// For more information on enabling Web API for empty projects, visit https://go.microsoft.com/fwlink/?LinkID=397860

namespace Easy_learn.WebApi.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class CourseController : ControllerBase
    {
        private readonly ICourseService _courseSerivce;
        private readonly ICommentService _commentService;
        public CourseController(ICourseService courseSerivce, ICommentService commentService)
        {
            _courseSerivce = courseSerivce;
            _commentService = commentService;
        }

        // GET: api/<CourseController>
        [HttpGet]
        public async Task<ActionResult<PagedDto<CourseListDto>>> Get(
            [FromQuery] int page = 1,
            [FromQuery] int pageSize = 20,
            CancellationToken cancellationToken = default)
        {
            var courses = await _courseSerivce.GetAll(page, pageSize, cancellationToken: cancellationToken);
            return Ok(courses);
        }

        /// <summary>
        /// Courses with advanced filters + paging - public (for the site courses page)
        /// </summary>
        [HttpGet("Filtered")]
        public async Task<ActionResult<PagedDto<CourseListDto>>> GetFiltered(
            [FromQuery] int page = 1,
            [FromQuery] int pageSize = 8,
            [FromQuery] string search = null,
            [FromQuery] int? categoryId = null,
            [FromQuery] string level = null,
            [FromQuery] string priceType = null,
            [FromQuery] string sort = null, CancellationToken cancellationToken = default)
        {
            var (items, total) = await _courseSerivce.GetFiltered(page, pageSize, search, categoryId, level, priceType, sort, cancellationToken: cancellationToken);

            return Ok(new PagedDto<CourseListDto>
            {
                Items = items,
                Page = page,
                PageSize = pageSize,
                TotalCount = total
            });
        }

        // GET api/<CourseController>/5
        [HttpGet("{id}")]
        public async Task<ActionResult<CourseDetailDto>> Get(
            int id,
            [FromQuery] int commentPage = 1,
            [FromQuery] int commentPageSize = 20,
            CancellationToken cancellationToken = default)
        {
            var course = await _courseSerivce.Get(id, User.Identity.Name, cancellationToken: cancellationToken);
            if (course == null)
            {
                return NotFound();
            }

            var comments = await _commentService.GetByCourse(course.Id, User.Identity.Name, commentPage, commentPageSize, cancellationToken: cancellationToken);
            course.Comments = comments.Items;
            course.CommentsPage = comments.Page;
            course.CommentsPageSize = comments.PageSize;
            course.CommentsTotalCount = comments.TotalCount;

            return Ok(course);
        }

        // POST api/<CourseController>
        [HttpPost]
        [Authorize(Policy = PolicyNames.TeacherOrAdmin)]
        [ProducesResponseType(typeof(Response), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(Response), StatusCodes.Status401Unauthorized)]
        [ProducesResponseType(typeof(Response), StatusCodes.Status403Forbidden)]
        [ProducesResponseType(typeof(Response), StatusCodes.Status422UnprocessableEntity)]
        public async Task<ActionResult<Response>> Post([FromBody] CreateCourseDto dto, CancellationToken cancellationToken)
        {
            var result = await _courseSerivce.Add(dto, User.Identity.Name, User.IsInRole(RoleNames.Admin), cancellationToken: cancellationToken);
            return this.ToActionResult(result);
        }

        // PUT api/<CourseController>/5
        [HttpPut("{id}")]
        [Authorize(Policy = PolicyNames.TeacherOrAdmin)]
        [ProducesResponseType(typeof(Response), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(Response), StatusCodes.Status401Unauthorized)]
        [ProducesResponseType(typeof(Response), StatusCodes.Status403Forbidden)]
        [ProducesResponseType(typeof(Response), StatusCodes.Status404NotFound)]
        [ProducesResponseType(typeof(Response), StatusCodes.Status409Conflict)]
        [ProducesResponseType(typeof(Response), StatusCodes.Status422UnprocessableEntity)]
        public async Task<ActionResult<Response>> Put(int id, [FromBody] UpdateCourseDto dto, CancellationToken cancellationToken)
        {
            var result = await _courseSerivce.Update(dto, id, User.IsInRole(RoleNames.Admin), cancellationToken: cancellationToken);
            return this.ToActionResult(result);
        }

        // DELETE api/<CourseController>/5
        [HttpDelete("{id}")]
        [Authorize(Policy = PolicyNames.AdminOnly)]
        public async Task<ActionResult> Delete(int id, CancellationToken cancellationToken)
        {
            await _courseSerivce.Delete(id, cancellationToken: cancellationToken);
            return NoContent();
        }

        [HttpGet("GetByAdmin")]
        [Authorize(Policy = PolicyNames.AdminOnly)]
        public async Task<ActionResult<List<CourseDetailDto>>> GetByAdmin(CancellationToken cancellationToken)
        {
            var courses = await _courseSerivce.GetByAdmin(cancellationToken: cancellationToken);

            return Ok(courses);
        }

        [HttpPost("Verify/{CourseId}")]
        [Authorize(Policy = PolicyNames.AdminOnly)]
        public async Task<ActionResult> Verify(int CourseId, CancellationToken cancellationToken)
        {
            await _courseSerivce.Verify(CourseId, cancellationToken: cancellationToken);

            return NoContent();
        }

        [HttpGet("GetByUser")]
        [Authorize(Policy = PolicyNames.AuthenticatedUser)]
        public async Task<ActionResult<PagedDto<CourseListDto>>> GetByUser(
            [FromQuery] int page = 1,
            [FromQuery] int pageSize = 20,
            CancellationToken cancellationToken = default)
        {
            var result = await _courseSerivce.GetByUser(User.Identity.Name, page, pageSize, cancellationToken: cancellationToken);
            return Ok(result);
        }

        [HttpGet("GetByTeacher")]
        [Authorize(Policy = PolicyNames.TeacherOnly)]
        public async Task<ActionResult<TeacherCoursePageDto>> GetByTeacher(
            [FromQuery] int page = 1,
            [FromQuery] int pageSize = 20,
            CancellationToken cancellationToken = default)
        {
            var result = await _courseSerivce.GetByTeacher(User.Identity.Name, page, pageSize, cancellationToken: cancellationToken);
            return Ok(result);
        }

        [HttpGet("GetByCategory/{categoryId}")]
        public async Task<ActionResult<PagedDto<CourseListDto>>> GetByCategory(
            int categoryId,
            [FromQuery] int page = 1,
            [FromQuery] int pageSize = 20,
            CancellationToken cancellationToken = default)
        {
            var result = await _courseSerivce.GetByCategory(categoryId, page, pageSize, cancellationToken: cancellationToken);
            return Ok(result);
        }
    }
}
