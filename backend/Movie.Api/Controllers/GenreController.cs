using System.Security.Claims;
using Microsoft.AspNetCore.Mvc;
using Movie.Dto.Genre;
using Movie.Common.Exceptions;
using Movie.Services.Interfaces;

using static Movie.Common.ApplicationConstans;

namespace Movie.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class GenreController : ControllerBase
    {
        private readonly IGenreService _genreService;
        private readonly ILogger<GenreController> _logger;

        public GenreController(IGenreService genreService, ILogger<GenreController> logger)
        {
            _genreService = genreService;
            _logger = logger;
        }

        [HttpGet]
        [Route("all")]
        public async Task<ActionResult<GenreCollectionDto>> GetAllGenresAsync([FromQuery] int page = 1)
        {
            try
            {
                GenreCollectionDto genresDto = await _genreService.GetAllGenresAsync(page);
                return Ok(genresDto);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, DefaultServerErrorMessage);
                return StatusCode(500, DefaultServerErrorMessage);
            }
        }

        [HttpGet]
        [Route("{id:long}")]
        public async Task<ActionResult<GenreWithMoviesDto>> GetGenreDetailsWithMoviesAsync([FromRoute] long id,
            [FromQuery] int page = 1)
        {
            try
            {
                Guid? userId = Guid.TryParse(User.FindFirstValue("sub"), out Guid parsedId) ? parsedId : null;
                
                GenreWithMoviesDto genreDetails = await _genreService.GetGenreDetailsWithMoviesAsync(id, page, userId);
                return Ok(genreDetails);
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
}