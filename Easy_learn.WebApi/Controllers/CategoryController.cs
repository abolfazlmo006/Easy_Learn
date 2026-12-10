using Easy_Learn.Application.DTOs.Category;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace Easy_learn.WebApi.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    [Authorize(Policy = PolicyNames.AdminOnly)]
    public class CategoryController : ControllerBase
    {
        private readonly ICategoryService _categoryService;

        public CategoryController(ICategoryService categoryService)
        {
            _categoryService = categoryService;
        }
        [HttpGet("Get")]
        [AllowAnonymous]
        public async Task<ActionResult<List<GetCategoryDto>>> Get(CancellationToken cancellationToken)
        {
            var categories = await _categoryService.GetAll(cancellationToken: cancellationToken);
            return Ok(categories);
        }

        [HttpPost]
        [ProducesResponseType(typeof(Response), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(Response), StatusCodes.Status401Unauthorized)]
        [ProducesResponseType(typeof(Response), StatusCodes.Status403Forbidden)]
        [ProducesResponseType(typeof(Response), StatusCodes.Status422UnprocessableEntity)]
        [ProducesResponseType(typeof(Response), StatusCodes.Status500InternalServerError)]
        public async Task<ActionResult<Response>> Add(CreateCategoryDto dto, CancellationToken cancellationToken)
        {
            var result = await _categoryService.Add(dto, cancellationToken: cancellationToken);
            return this.ToActionResult(result);
        }

        [HttpPut("{Id}")]
        [ProducesResponseType(typeof(Response), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(Response), StatusCodes.Status401Unauthorized)]
        [ProducesResponseType(typeof(Response), StatusCodes.Status403Forbidden)]
        [ProducesResponseType(typeof(Response), StatusCodes.Status404NotFound)]
        [ProducesResponseType(typeof(Response), StatusCodes.Status422UnprocessableEntity)]
        [ProducesResponseType(typeof(Response), StatusCodes.Status500InternalServerError)]
        public async Task<ActionResult<Response>> Update(UpdateCategoryDto dto , int Id, CancellationToken cancellationToken)
        {
            var result = await _categoryService.Update(dto, Id, cancellationToken: cancellationToken);
            return this.ToActionResult(result);
        }

        [HttpDelete("{Id}")]
        public async Task<ActionResult> Delete(int Id, CancellationToken cancellationToken)
        {
            await _categoryService.Delete(Id, cancellationToken: cancellationToken);
            return NoContent();
        }
    }
}
