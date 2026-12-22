using Movie.Data.Entities;
using Movie.Data.Entities.Enums;

namespace Movie.Tests.Support;

/// <summary>Builds valid entities. Tests set only the values they care about.</summary>
public static class TestData
{
    public static readonly DateTime Day = new(2024, 5, 17, 10, 0, 0, DateTimeKind.Utc);

    public static AppUser User(string name = "ivan") => new()
    {
        Id = Guid.NewGuid(),
        UserName = name,
        NormalizedUserName = name.ToUpperInvariant(),
        Email = $"{name}@example.com",
        NormalizedEmail = $"{name}@example.com".ToUpperInvariant(),
        SecurityStamp = Guid.NewGuid().ToString(),
        CreatedAt = Day
    };

    public static MovieEntity Movie(string title = "Heat", long views = 0, long? tmdbId = null) => new()
    {
        Title = title,
        Description = $"About {title}",
        TimeLong = 170,
        Budget = 60_000_000,
        Status = MovieStatus.Released,
        ReleaseDate = new DateTime(1995, 12, 15, 0, 0, 0, DateTimeKind.Utc),
        Views = views,
        TmdbId = tmdbId,
        CreatedAt = Day
    };

    public static List<MovieEntity> Movies(int count)
        => Enumerable.Range(1, count).Select(i => Movie($"Movie {i:D3}")).ToList();

    public static Genre Genre(string name = "Drama", long? tmdbId = null) => new() { Name = name, TmdbId = tmdbId };

    public static Director Director(string name = "Michael Mann", long? tmdbId = null)
        => new() { Name = name, TmdbId = tmdbId };

    public static ProducerCompany Company(string name = "Warner Bros.", long? tmdbId = null)
        => new() { Name = name, TmdbId = tmdbId };

    public static Rating Rating(MovieEntity movie, AppUser user, double value)
        => new() { Movie = movie, User = user, Value = value };

    public static Comment Comment(MovieEntity movie, AppUser user, string content = "Great movie!",
        Comment? parent = null, DateTime? createdAt = null) => new()
    {
        Movie = movie,
        User = user,
        Content = content,
        ParentComment = parent,
        CreatedAt = createdAt ?? Day
    };

    public static MovieLike Like(MovieEntity movie, AppUser user) => new() { Movie = movie, User = user };

    public static CommentLike Like(Comment comment, AppUser user) => new() { Comment = comment, User = user };
}
