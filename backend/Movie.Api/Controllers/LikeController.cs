using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Movie.Common.Exceptions;
using Movie.Services.Interfaces;

using static Movie.Common.ApplicationConstans;

namespace Movie.Controllers;

[ApiController]
[Authorize]
[Route("api/[controller]")]
public class LikeController: ControllerBase
{
    private readonly ILikeService _likeService;
    private readonly ILogger<LikeController> _logger;
    
    public LikeController(ILikeService likeService, ILogger<LikeController> logger)
    {
        _likeService = likeService;
        _logger = logger;
    }

    [HttpPost]
    [Route("{movieId}/movie-like")]
    public async Task<ActionResult> LikeMovie([FromRoute] int movieId)
    {
        try
        {
            Guid userId = Guid.Parse(User.FindFirstValue("sub")!);

            await _likeService.CreateMovieLikeAsync(movieId, userId);
            return Ok();
        }
        catch (EntityNotFoundException)
        {
            return NotFound();
        }
        catch (EntityAlreadyExistsException)
        {
            return Ok();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, DefaultServerErrorMessage);
            return StatusCode(500, DefaultServerErrorMessage);
        }
    }

    [HttpPost]
    [Route("{commentId}/comment-like")]
    public async Task<ActionResult> LikeComment([FromRoute] int commentId)
    {
        try
        {
            Guid userId = Guid.Parse(User.FindFirstValue("sub")!);

            await _likeService.CreateCommentLikeAsync(commentId, userId);
            return Ok();
        }
        catch (EntityNotFoundException)
        {
            return NotFound();
        }
        catch (EntityAlreadyExistsException)
        {
            return Ok();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, DefaultServerErrorMessage);
            return StatusCode(500, DefaultServerErrorMessage);
        }
    }
    
    [HttpDelete]
    [Route("{movieId}/movie-like")]
    public async Task<ActionResult> UnlikeMovie([FromRoute] int movieId)
    {
        try
        {
            Guid userId = Guid.Parse(User.FindFirstValue("sub")!);

            await _likeService.RemoveMovieLikeAsync(movieId, userId);
            return Ok();
        }
        catch (EntityNotFoundException)
        {
            return NotFound();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, DefaultServerErrorMessage);
            return StatusCode(500, DefaultServerErrorMessage);
        }
    }
    
    [HttpDelete]
    [Route("{commentId}/comment-like")]
    public async Task<ActionResult> UnlikeComment([FromRoute] int commentId)
    {
        try
        {
            Guid userId = Guid.Parse(User.FindFirstValue("sub")!);

            await _likeService.RemoveCommentLikeAsync(commentId, userId);
            return Ok();
        }
        catch (EntityNotFoundException)
        {
            return NotFound();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, DefaultServerErrorMessage);
            return StatusCode(500, DefaultServerErrorMessage);
        }
    }
}