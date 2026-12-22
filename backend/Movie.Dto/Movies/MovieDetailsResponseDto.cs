using Movie.Dto.Comments;
using Movie.Dto.Director;
using Movie.Dto.Genre;
using Movie.Dto.ProducerComapny;

namespace Movie.Dto.Movies;

public class MovieDetailsResponseDto: MovieFromCollectionDto
{
    public string Description { get; set; } = null!;
    
    public double Budget { get; set; }
    
    public string? BackdropUrl { get; set; } = null!;
    
    public string ReleaseDate { get; set; } = null!;
    
    public bool IsAdult { get; set; }
    
    public ICollection<GenreDto> Genres { get; set; } 
        = new List<GenreDto>();
    
    public ICollection<ProducerCompanyDetails> ProducerCompanies { get; set; } 
        = new List<ProducerCompanyDetails>();
    
    public ICollection<DirectorDto> Directors { get; set; }
        = new List<DirectorDto>();

    public CommentsCollectionDto Comments { get; set; } = null!;
}