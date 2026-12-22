using System.Text.Json.Serialization;
using Movie.Dto.TMDB.Cast;
using Movie.Dto.TMDB.Genre;
using Movie.Dto.TMDB.ProductionCompany;

namespace Movie.Dto.TMDB.Movie;

public class MovieDetailsResponseDto: MovieResponseDto
{
    [JsonPropertyName("budget")]
    public long Budget { get; set; }

    [JsonPropertyName("genres")]
    public List<GenreResponseDto> GenreResponseDtos { get; set; }
        = new List<GenreResponseDto>();

    [JsonPropertyName("imdb_id")]
    public string? ImdbId { get; set; }

    [JsonPropertyName("production_companies")]
    public List<ProductionComapnyResponseDto> ProductionCompanies { get; set; }
        = new List<ProductionComapnyResponseDto>();

    [JsonPropertyName("runtime")]
    public int Runtime { get; set; }

    [JsonPropertyName("status")]
    public string Status { get; set; } = null!;

    [JsonPropertyName("credits")] 
    public CreditsDto CreditsDto { get; set; } = null!;
}