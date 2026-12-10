using Easy_Learn.Application.DTOs.CommentDto;
using Easy_Learn.Domain.Entities;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Identity;

// For more information on enabling Web API for empty projects, visit https://go.microsoft.com/fwlink/?LinkID=397860

namespace Easy_learn.WebApi.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class CommentController : ControllerBase
    {
        private readonly ICommentService _commentService;
        private readonly UserManager<UserEntity> _userManager;

        public CommentController(ICommentService commentService, UserManager<UserEntity> userManager)
        {
            _commentService = commentService;
            _userManager = userManager;
        }

        // GET: api/<CommentController>
        [HttpGet("GetByAdmin")]
        [Authorize(Policy = PolicyNames.AdminOnly)]
        public async Task<ActionResult<List<CommentsDto>>> GetByAdmin(CancellationToken cancellationToken)
        {
            var comments = await _commentService.GetByAdmin(cancellationToken: cancellationToken);
            return Ok(comments);
        }

        // GET api/<CommentController>/5
        [HttpGet("GetByCourse/{CourseId}")]
        public async Task<ActionResult<List<CommentsDto>>> GetByCourse(int CourseId, CancellationToken cancellationToken)
        {
            var comments = await _commentService.GetByCourse(CourseId,User.Identity.Name, cancellationToken: cancellationToken);
            return Ok(comments);
        }

        // POST api/<CommentController>
        [HttpPost("{CourseId}")]
        [Authorize]
        [ProducesResponseType(typeof(Response), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(Response), StatusCodes.Status401Unauthorized)]
        [ProducesResponseType(typeof(Response), StatusCodes.Status404NotFound)]
        [ProducesResponseType(typeof(Response), StatusCodes.Status422UnprocessableEntity)]
        public async Task<ActionResult<Response>> Post(int CourseId, [FromBody] CreateCommentDto dto, CancellationToken cancellationToken)
        {
            var result = await _commentService.Add(dto, User.Identity.Name, CourseId, cancellationToken: cancellationToken);
            return this.ToActionResult(result);
        }

        // PUT api/<CommentController>/5
        [HttpPut("{id}")]
        [Authorize]
        [ProducesResponseType(typeof(Response), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(Response), StatusCodes.Status401Unauthorized)]
        [ProducesResponseType(typeof(Response), StatusCodes.Status403Forbidden)]
        [ProducesResponseType(typeof(Response), StatusCodes.Status422UnprocessableEntity)]
        public async Task<ActionResult<Response>> Put(int id, [FromBody] UpdateCommentDto dto, CancellationToken cancellationToken)
        {
            var result = await _commentService.Update(dto, User.Identity.Name, id, cancellationToken: cancellationToken);
            return this.ToActionResult(result);
        }

        // DELETE api/<CommentController>/5
        [HttpDelete("{id}")]
        [Authorize]
        public async Task<ActionResult> Delete(int id, CancellationToken cancellationToken)
        {
            await _commentService.Delete(id , User.Identity.Name, cancellationToken: cancellationToken);
            return NoContent();
        }

        [HttpGet("GetByUser")]
        [Authorize]
        public async Task<ActionResult<List<CommentsDto>>> GetByUser(CancellationToken cancellationToken)
        {
            var result = await _commentService.GetByUser(User.Identity.Name, cancellationToken: cancellationToken);

            return Ok(result);
        }
        [HttpGet("Verify/{CommentId}")]
        [Authorize(Policy = PolicyNames.CommentModerator)]
        [ProducesResponseType(StatusCodes.Status204NoContent)]
        [ProducesResponseType(typeof(Response), StatusCodes.Status401Unauthorized)]
        [ProducesResponseType(typeof(Response), StatusCodes.Status403Forbidden)]
        [ProducesResponseType(typeof(Response), StatusCodes.Status404NotFound)]
        public async Task<ActionResult<Response>> Verify(int CommentId, CancellationToken cancellationToken)
        {
            var result = await _commentService.Verify(CommentId, cancellationToken: cancellationToken);
            if (result.SuccessFul)
            {
                return NoContent();
            }
            return this.ToActionResult(result);
        }

        // Reply endpoints
        [HttpPost("Reply")]
        [Authorize]
        [ProducesResponseType(typeof(Response), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(Response), StatusCodes.Status401Unauthorized)]
        [ProducesResponseType(typeof(Response), StatusCodes.Status404NotFound)]
        [ProducesResponseType(typeof(Response), StatusCodes.Status422UnprocessableEntity)]
        public async Task<ActionResult<Response>> AddReply([FromBody] CreateCommentReplyDto dto, CancellationToken cancellationToken)
        {
            var result = await _commentService.AddReply(dto, User.Identity.Name, cancellationToken: cancellationToken);
            return this.ToActionResult(result);
        }

        [HttpPut("Reply/{id}")]
        [Authorize]
        [ProducesResponseType(typeof(Response), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(Response), StatusCodes.Status401Unauthorized)]
        [ProducesResponseType(typeof(Response), StatusCodes.Status403Forbidden)]
        [ProducesResponseType(typeof(Response), StatusCodes.Status404NotFound)]
        [ProducesResponseType(typeof(Response), StatusCodes.Status422UnprocessableEntity)]
        public async Task<ActionResult<Response>> UpdateReply(int id, [FromBody] UpdateCommentReplyDto dto, CancellationToken cancellationToken)
        {
            var result = await _commentService.UpdateReply(dto, User.Identity.Name, id, cancellationToken: cancellationToken);
            return this.ToActionResult(result);
        }

        [HttpDelete("Reply/{id}")]
        [Authorize]
        public async Task<ActionResult> DeleteReply(int id, CancellationToken cancellationToken)
        {
            await _commentService.DeleteReply(id, User.Identity.Name, cancellationToken: cancellationToken);
            return NoContent();
        }

        [HttpGet("Replies/{commentId}")]
        public async Task<ActionResult<List<CommentReplyDto>>> GetReplies(int commentId, CancellationToken cancellationToken)
        {
            var result = await _commentService.GetRepliesByComment(commentId, cancellationToken: cancellationToken);
            return Ok(result);
        }

        // Reaction endpoints
        [HttpPost("Reaction")]
        [Authorize]
        [ProducesResponseType(typeof(Response), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(Response), StatusCodes.Status401Unauthorized)]
        [ProducesResponseType(typeof(Response), StatusCodes.Status404NotFound)]
        [ProducesResponseType(typeof(Response), StatusCodes.Status409Conflict)]
        public async Task<ActionResult<Response>> AddReaction([FromBody] CreateCommentReactionDto dto, CancellationToken cancellationToken)
        {
            var user = await _userManager.FindByNameAsync(User.Identity.Name);
            var result = await _commentService.AddReaction(dto, user.Id, cancellationToken: cancellationToken);
            return this.ToActionResult(result);
        }

        [HttpDelete("Reaction/{commentId}")]
        [Authorize]
        [ProducesResponseType(typeof(Response), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(Response), StatusCodes.Status401Unauthorized)]
        [ProducesResponseType(typeof(Response), StatusCodes.Status404NotFound)]
        public async Task<ActionResult<Response>> RemoveReaction(int commentId, CancellationToken cancellationToken)
        {
            var user = await _userManager.FindByNameAsync(User.Identity.Name);
            var result = await _commentService.RemoveReaction(commentId, user.Id, cancellationToken: cancellationToken);
            return this.ToActionResult(result);
        }

        [HttpGet("Reaction/{commentId}")]
        [Authorize]
        public async Task<ActionResult<CommentReactionDto?>> GetReactionStatus(int commentId, CancellationToken cancellationToken)
        {
            var user = await _userManager.FindByNameAsync(User.Identity.Name);
            var result = await _commentService.GetUserReactionStatus(commentId, user.Id, cancellationToken: cancellationToken);
            return Ok(result);
        }
    }
}
