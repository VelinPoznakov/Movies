using Movie.Dto.Director;

namespace Movie.Services.Interfaces;

public interface IDirectorService
{
    Task<DirectorCollectionDto> GetAllDirectorsAsync(int page);

    Task<DirectorWithMoviesDto> GetDirectorDetailsWithMoviesAsync(long id, int page, Guid? userId);
}
