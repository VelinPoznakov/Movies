using Movie.Dto.Movies;

namespace Movie.Services.Interfaces
{
    public interface IMovieService
    {
        Task<MovieDetailsResponseDto> GetMovieDetailsAsync(long id, Guid? userId);
        Task<MovieCollectionResponseDto> GetMovieCollectionsAsync(int page, Guid? userId);
    }
    
    
}
