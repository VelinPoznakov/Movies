using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Movie.Dto.Comments;
using Movie.Common.Exceptions;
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
                Guid? userId = Guid.TryParse(User.FindFirstValue("sub"), out Guid parsedId) ? parsedId : null;
                
                CommentsCollectionDto comments = await _commentService
                    .GetAllCommentsAsync(movieId, page, userId);
                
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
                Guid userId = Guid.Parse(User.FindFirstValue("sub")!);
                
                await _commentService.DeleteCommentAsync(commentId, userId);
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

        [HttpPost]
        [Route("create")]
        public async Task<ActionResult> CreateCommentAsync(CreateCommentDto commentDto)
        {
            try
            {
                Guid userId = Guid.Parse(User.FindFirstValue("sub")!);
                
                await _commentService.CreateCommentAsync(commentDto, userId);
                return Ok();
            }
            catch (EntityNotFoundException)
            {
                return BadRequest();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, DefaultServerErrorMessage);
                return StatusCode(500, DefaultServerErrorMessage);
            }
        }
        
        [HttpPut]
        [Route("{commentId:long}/edit")]
        public async Task<ActionResult> EditCommentAsync([FromBody] EditCommentDto commentDto)
        {
            try
            {
                Guid userId = Guid.Parse(User.FindFirstValue("sub")!);
                
                await _commentService.EditCommentAsync(commentDto, userId);
                return Ok();
            }
            catch (Exception ex) 
                when (ex is EntityNotFoundException || ex is UnauthorizedAccessException)
            {
                return BadRequest();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, DefaultServerErrorMessage);
                return StatusCode(500, DefaultServerErrorMessage);
            }
        }

        [HttpPost]
        [Route("reply")]
        public async Task<ActionResult> CreateReplyAsync(CreateReplyDto replyDto)
        {
            try
            {
                Guid userId = Guid.Parse(User.FindFirstValue("sub")!);
                
                await _commentService.CreateReplyAsync(replyDto, userId);
                return Ok();
            }
            catch (EntityNotFoundException)
            {
                return BadRequest();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, DefaultServerErrorMessage);
                return StatusCode(500, DefaultServerErrorMessage);
            }
        }
    }
    
    
}