using System.Security.Claims;
using Microsoft.AspNetCore.Mvc;
using Movie.Dto.Director;
using Movie.Common.Exceptions;
using Movie.Services.Interfaces;

using static Movie.Common.ApplicationConstans;

namespace Movie.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class DirectorController: ControllerBase
    {
        private readonly IDirectorService _service;
        private readonly ILogger<DirectorController> _logger;

        public DirectorController(IDirectorService service, ILogger<DirectorController> logger)
        {
            _service = service;
            _logger = logger;
        }

        [HttpGet]
        [Route("all")]
        public async Task<ActionResult<DirectorCollectionDto>> GetAllMoviesAsync([FromQuery]int page = 1)
        {
            try
            {
                DirectorCollectionDto dto = await _service
                    .GetAllDirectorsAsync(page);
                
                return Ok(dto);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, DefaultServerErrorMessage);
                return StatusCode(500, DefaultServerErrorMessage);
            }
        }
        
        [HttpGet]
        [Route("{id:long}")]
        public async Task<ActionResult<DirectorWithMoviesDto>> GetDirectorWithMovieAsync(
            [FromRoute] long id,
            [FromQuery] int moviesPage = 1)
        {
            try
            {
                Guid? userId = Guid.TryParse(User.FindFirstValue("sub"), out Guid parsedId) ? parsedId : null;
                
                DirectorWithMoviesDto dto = await _service
                    .GetDirectorDetailsWithMoviesAsync(id, moviesPage, userId);

                return Ok(dto);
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