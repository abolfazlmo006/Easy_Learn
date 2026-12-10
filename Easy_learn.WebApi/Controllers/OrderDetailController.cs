using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

// For more information on enabling Web API for empty projects, visit https://go.microsoft.com/fwlink/?LinkID=397860

namespace Easy_learn.WebApi.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    [Authorize(Policy = PolicyNames.AuthenticatedUser)]
    public class OrderDetailController : ControllerBase
    {
        private readonly IOrderDetailService _orderDetailService;

        public OrderDetailController(IOrderDetailService orderDetailService)
        {
            _orderDetailService = orderDetailService;
        }

        [HttpPost("{CourseId}")]
        [ProducesResponseType(typeof(Response), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(Response), StatusCodes.Status401Unauthorized)]
        [ProducesResponseType(typeof(Response), StatusCodes.Status409Conflict)]
        [ProducesResponseType(typeof(Response), StatusCodes.Status500InternalServerError)]
        public async Task<ActionResult<Response>> AddOrderDetail(int CourseId, CancellationToken cancellationToken)
        {
            var result = await _orderDetailService.Add(CourseId, User.Identity.Name, cancellationToken: cancellationToken);
            return this.ToActionResult(result);
        }

        [HttpDelete("{Id}")]
        public async Task DeleteOrderDetail(int Id, CancellationToken cancellationToken)
        {
            await _orderDetailService.Delete(Id, cancellationToken: cancellationToken);
        }
    }
}
