using System.Security.Claims;
using Microsoft.AspNetCore.Mvc;
using Movie.Dto.Movies;
using Movie.Common.Exceptions;
using Movie.Services.Interfaces;

using static Movie.Common.ApplicationConstans;

namespace Movie.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class MoviesController: ControllerBase
    {
        private readonly IMovieService _service;
        private readonly ILogger<MoviesController> _logger;
        private readonly ICommentService _commentService;

        public MoviesController(
            IMovieService service,
            ICommentService commentService,
            ILogger<MoviesController> logger)
        {
            _service = service;
            _logger = logger;
            _commentService = commentService;
        }
        
        [HttpGet]
        [Route("{id:long}")]
        public async Task<ActionResult<MovieDetailsResponseDto>> GetMovieDetailsAsync([FromRoute]long id)
        {
            try
            {
                Guid? userId = Guid.TryParse(User.FindFirstValue("sub"), out Guid parsedId) 
                    ? parsedId : null;
                
                MovieDetailsResponseDto movieDetails = await _service.GetMovieDetailsAsync(id, userId);
                
                movieDetails.Comments = await _commentService.GetAllCommentsAsync(id, 1, userId);
                
                return Ok(movieDetails);
            }
            catch (EntityNotFoundException ex)
            {
                _logger.LogInformation(ex.Message);
                return NotFound();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, DefaultServerErrorMessage);
                return StatusCode(500, DefaultServerErrorMessage);
            }
        }

        [HttpGet]
        [Route("all")]
        public async Task<ActionResult<MovieCollectionResponseDto>> GetAllMoviesAsync([FromQuery] int page = 1)
        {
            try
            {
                Guid? userId = Guid.TryParse(User.FindFirstValue("sub"), out Guid parsedId) ? parsedId : null;
                
                MovieCollectionResponseDto moviesDto = await _service
                    .GetMovieCollectionsAsync(page, userId);
                
                return Ok(moviesDto);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, DefaultServerErrorMessage);
                return StatusCode(500, DefaultServerErrorMessage);
            }
        }
    }
}