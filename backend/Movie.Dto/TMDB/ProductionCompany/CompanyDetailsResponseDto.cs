using System.Text.Json.Serialization;

namespace Movie.Dto.TMDB.ProductionCompany;

public class CompanyDetailsResponseDto
{
    [JsonPropertyName("id")]
    public long TmdbId { get; set; }

    [JsonPropertyName("logo_path")]
    public string? LogoPath { get; set; }
}
