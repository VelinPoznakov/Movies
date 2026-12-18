using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Movie.Dtos.Comments;
using Movie.Exceptions;
using Movie.Services.Interfaces;

using static Movie.Common.ApplicationConstans;

namespace Movie.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    [Authorize]
    public class CommentController: ControllerBase
    {
        private readonly ICommentService _commentService;
        private readonly ILogger<CommentController> _logger;

        public CommentController(ICommentService commentService, ILogger<CommentController> logger)
        {
            _commentService = commentService;
            _logger = logger;
        }

        [HttpGet]
        [AllowAnonymous]
        [Route("{movieId:long}/all")]
        public async Task<ActionResult<CommentsCollectionDto>> GetAllCommentsAsync([FromRoute] long movieId, [FromQuery] int page = 1)
        {
            try
            {
                CommentsCollectionDto comments = await _commentService
                    .GetAllCommentsAsync(movieId, page);
                
                return Ok(comments);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, DefaultServerErrorMessage);
                return StatusCode(500, DefaultServerErrorMessage);
            }
        }
        
        [HttpGet]
        [Route("{commentId:long}")]
        public async Task<ActionResult<SingleCommentDto>> GetCommentAsync([FromRoute] long commentId)
        {
            try
            {
                SingleCommentDto comment = await _commentService
                    .GetCommentAsync(commentId);

                return Ok(comment);
            }
            catch (EntityNotFoundException ex)
            {
                return BadRequest(ex.Message);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, DefaultServerErrorMessage);
                return StatusCode(500, DefaultServerErrorMessage);
            }
        }

        [HttpDelete]
        [Route("{commentId:long}/delete")]
        public async Task<ActionResult> DeleteCommentAsync([FromRoute] long commentId)
        {
            try
            {
                await _commentService.DeleteCommentAsync(commentId);
                return Ok();
            }
            catch (EntityNotFoundException ex)
            {
                return BadRequest(ex.Message);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, DefaultServerErrorMessage);
                return StatusCode(500, DefaultServerErrorMessage);
            }
        }
    }
    
    
}