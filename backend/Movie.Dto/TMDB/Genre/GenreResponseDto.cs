using System.Text.Json.Serialization;

namespace Movie.Dto.TMDB.Genre;

public class GenreResponseDto
{
    [JsonPropertyName("id")]
    public long TmdbId { get; set; }

    [JsonPropertyName("name")]
    public string Name { get; set; } = null!;
}