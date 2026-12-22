using Movie.Dto.TMDB.Cast;
using Movie.Dto.TMDB.Movie;
using Movie.Dto.TMDB.Person;
using Movie.Dto.TMDB.ProductionCompany;
using Movie.Infrastructure.ExternalSystems.Contracts;

namespace Movie.Tests.Support;

/// <summary>An in-memory TMDB. Tests fill the dictionaries; nothing goes to the internet.</summary>
public sealed class FakeTmdb : ITMDBHandler
{
    public Dictionary<long, MovieDetailsResponseDto> Movies { get; } = new();
    public Dictionary<long, string?> PersonImages { get; } = new();
    public Dictionary<long, string?> CompanyImages { get; } = new();
    public Dictionary<int, long[]> DiscoverPages { get; } = new();
    public HashSet<string> MissingImages { get; } = new();
    public Queue<Exception> DetailErrors { get; } = new();
    public int? ReportedTotalPages { get; set; }

    public List<(DateOnly From, DateOnly To, int Page)> DiscoverCalls { get; } = new();
    public List<long> DetailCalls { get; } = new();
    public List<string> ImageCalls { get; } = new();

    public MovieDetailsResponseDto AddMovie(long tmdbId, Action<MovieDetailsResponseDto>? change = null)
    {
        MovieDetailsResponseDto movie = new()
        {
            TmdbId = tmdbId,
            Title = $"Movie {tmdbId}",
            Description = "A story",
            Runtime = 120,
            Status = "Released",
            ReleaseDate = "2020-02-03",
            CreditsDto = new CreditsDto()
        };

        change?.Invoke(movie);
        Movies[tmdbId] = movie;
        return movie;
    }

    public Task<MovieCollectionResponseDto?> DiscoverMoviesAsync(DateOnly fromDate, DateOnly toDate, int page = 1)
    {
        DiscoverCalls.Add((fromDate, toDate, page));

        if (!DiscoverPages.TryGetValue(page, out long[]? ids))
            return Task.FromResult<MovieCollectionResponseDto?>(null);

        return Task.FromResult<MovieCollectionResponseDto?>(new MovieCollectionResponseDto
        {
            Page = page,
            TotalPages = ReportedTotalPages ?? DiscoverPages.Count,
            Movies = ids.Select(id => new MovieResponseDto { TmdbId = id }).ToList()
        });
    }

    public Task<MovieDetailsResponseDto?> GetMovieDetailsAsync(long tmdbId, bool includeCast = false)
    {
        DetailCalls.Add(tmdbId);

        if (DetailErrors.TryDequeue(out Exception? error))
            throw error;

        return Task.FromResult(Movies.GetValueOrDefault(tmdbId));
    }

    public Task<PersonResponseDto?> GetPersonAsync(long tmdbId)
        => Task.FromResult(PersonImages.TryGetValue(tmdbId, out string? path)
            ? new PersonResponseDto { TmdbId = tmdbId, ProfilePath = path }
            : null);

    public Task<CompanyDetailsResponseDto?> GetCompanyAsync(long tmdbId)
        => Task.FromResult(CompanyImages.TryGetValue(tmdbId, out string? path)
            ? new CompanyDetailsResponseDto { TmdbId = tmdbId, LogoPath = path }
            : null);

    public Task<Stream?> GetImageStreamAsync(string imagePath)
    {
        ImageCalls.Add(imagePath);

        return Task.FromResult<Stream?>(MissingImages.Contains(imagePath)
            ? null
            : new MemoryStream([1, 2, 3]));
    }
}
