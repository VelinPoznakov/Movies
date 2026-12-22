using Movie.Dto.Movies;

namespace Movie.Dto.Director;

public class DirectorWithMoviesDto: DirectorDto
{
    public ICollection<MovieFromCollectionDto> Movies { get; set; }
        = new List<MovieFromCollectionDto>();

    public int Page { get; set; }

    public int TotalPages { get; set; }
}
