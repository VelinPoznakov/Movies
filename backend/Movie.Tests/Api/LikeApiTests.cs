using System.Net;
using System.Net.Http.Json;
using Movie.Data.Entities;
using Movie.Dto.Comments;
using Movie.Dto.Director;
using Movie.Dto.Genre;
using Movie.Dto.Movies;
using Movie.Tests.Support;

namespace Movie.Tests.Api;

public class LikeApiTests(MovieApiFactory factory) : ApiTest(factory)
{
    private const string MovieLike = "/api/Like/1/movie-like";
    private const string CommentLike = "/api/Like/1/comment-like";
    private const string ReplyLike = "/api/Like/2/comment-like";

    private SignedInUser _ivan = null!;
    private SignedInUser _maria = null!;

    // Movie 1 has a genre, a director, comment 1 and its reply 2.
    public override async Task InitializeAsync()
    {
        await base.InitializeAsync();

        MovieEntity movie = TestData.Movie("Heat");
        movie.MoviesGenres.Add(new MoviesGenres { Genre = TestData.Genre() });
        movie.MoviesDirectors.Add(new MoviesDirectors { Director = TestData.Director() });
        AppUser author = TestData.User("author");
        Comment comment = TestData.Comment(movie, author);
        await Database.SeedAsync(comment);
        await Database.SeedAsync(new Comment { MovieId = 1, UserId = author.Id, Content = "I agree", ParentCommentId = 1 });

        _ivan = await SignInAsync("ivan");
        _maria = await SignInAsync("maria");
    }

    [Fact]
    public async Task Movie_page_and_list_show_its_likes_and_whether_i_liked_it()
    {
        await _ivan.Client.PostAsync(MovieLike, null);

        Assert.All(await MovieEverywhereAsync(_ivan.Client), m => Assert.Equal((1L, true), (m.Likes, m.IsLiked)));
        Assert.All(await MovieEverywhereAsync(_maria.Client), m => Assert.Equal((1L, false), (m.Likes, m.IsLiked)));
        Assert.All(await MovieEverywhereAsync(Client), m => Assert.Equal((1L, false), (m.Likes, m.IsLiked)));

        await _maria.Client.PostAsync(MovieLike, null);
        await _ivan.Client.DeleteAsync(MovieLike);

        Assert.All(await MovieEverywhereAsync(_ivan.Client), m => Assert.Equal((1L, false), (m.Likes, m.IsLiked)));
        Assert.All(await MovieEverywhereAsync(_maria.Client), m => Assert.Equal((1L, true), (m.Likes, m.IsLiked)));
    }

    [Fact]
    public async Task Comments_and_replies_show_their_own_likes()
    {
        await _ivan.Client.PostAsync(CommentLike, null);
        await _maria.Client.PostAsync(CommentLike, null);
        await _maria.Client.PostAsync(ReplyLike, null);

        foreach ((HttpClient client, bool likesComment, bool likesReply) in new[]
                 { (_ivan.Client, true, false), (_maria.Client, true, true), (Client, false, false) })
        {
            CommentsCollectionDto list = (await client.GetFromJsonAsync<CommentsCollectionDto>("/api/Comment/1/all"))!;
            MovieDetailsResponseDto movie = (await client.GetFromJsonAsync<MovieDetailsResponseDto>("/api/Movies/1"))!;

            foreach (CommentDto comment in new[] { list.Comments.Single(), movie.Comments.Comments.Single() })
            {
                Assert.Equal((2L, likesComment), (comment.Likes, comment.IsLiked));
                Assert.Equal((1L, likesReply), (comment.ReplyDtos.Single().Likes, comment.ReplyDtos.Single().IsLiked));
            }
        }
    }

    [Theory]
    [InlineData(MovieLike)]
    [InlineData(CommentLike)]
    public async Task Liking_twice_is_not_an_error_and_counts_once(string url)
    {
        Assert.Equal(HttpStatusCode.OK, (await _ivan.Client.PostAsync(url, null)).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await _ivan.Client.PostAsync(url, null)).StatusCode);

        MovieDetailsResponseDto movie = (await Client.GetFromJsonAsync<MovieDetailsResponseDto>("/api/Movies/1"))!;
        Assert.Equal(1, url == MovieLike ? movie.Likes : movie.Comments.Comments.Single().Likes);
    }

    [Theory]
    [InlineData(MovieLike)]
    [InlineData(CommentLike)]
    public async Task Visitors_cannot_like_or_unlike(string url)
    {
        Assert.Equal(HttpStatusCode.Unauthorized, (await Client.PostAsync(url, null)).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await Client.DeleteAsync(url)).StatusCode);
    }

    [Theory]
    [InlineData("/api/Like/99/movie-like")]
    [InlineData("/api/Like/99/comment-like")]
    public async Task Things_that_do_not_exist_are_not_found(string url)
    {
        Assert.Equal(HttpStatusCode.NotFound, (await _ivan.Client.PostAsync(url, null)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await _ivan.Client.DeleteAsync(url)).StatusCode);
    }

    [Fact]
    public async Task A_user_cannot_remove_someone_elses_like()
    {
        await _ivan.Client.PostAsync(MovieLike, null);

        Assert.Equal(HttpStatusCode.NotFound, (await _maria.Client.DeleteAsync(MovieLike)).StatusCode);

        Assert.Equal(1, (await Client.GetFromJsonAsync<MovieDetailsResponseDto>("/api/Movies/1"))!.Likes);
    }

    [Theory]
    [InlineData(CommentLike)]
    [InlineData(ReplyLike)]
    public async Task A_comment_or_reply_can_be_unliked_and_liked_again(string url)
    {
        foreach (bool like in new[] { true, false, true })
        {
            HttpResponseMessage response = like ? await _ivan.Client.PostAsync(url, null) : await _ivan.Client.DeleteAsync(url);
            Assert.Equal(HttpStatusCode.OK, response.StatusCode);

            CommentDto comment = (await _ivan.Client.GetFromJsonAsync<CommentsCollectionDto>("/api/Comment/1/all"))!.Comments.Single();
            CommentDto liked = url == CommentLike ? comment : comment.ReplyDtos.Single();
            Assert.Equal((like ? 1L : 0L, like), (liked.Likes, liked.IsLiked));
        }
    }

    [Theory]
    [InlineData(MovieLike)]
    [InlineData(CommentLike)]
    public async Task Unliking_something_i_did_not_like_is_not_found(string url)
        => Assert.Equal(HttpStatusCode.NotFound, (await _ivan.Client.DeleteAsync(url)).StatusCode);

    [Fact]
    public async Task Likes_of_different_movies_and_comments_are_not_mixed()
    {
        await Database.SeedAsync(TestData.Movie("Ali"), TestData.Movie("Collateral"),
            new Comment { MovieId = 1, UserId = _maria.Id, Content = "Second comment" });

        await _ivan.Client.PostAsync("/api/Like/2/movie-like", null);
        await _maria.Client.PostAsync("/api/Like/2/movie-like", null);
        await _maria.Client.PostAsync("/api/Like/3/movie-like", null);
        await _ivan.Client.PostAsync("/api/Like/3/comment-like", null);

        MovieCollectionResponseDto movies = (await _ivan.Client.GetFromJsonAsync<MovieCollectionResponseDto>("/api/Movies/all"))!;
        Assert.Equal([(1L, 0L, false), (2L, 2L, true), (3L, 1L, false)],
            movies.Movies.OrderBy(m => m.Id).Select(m => (m.Id, m.Likes, m.IsLiked)));

        CommentsCollectionDto comments = (await _ivan.Client.GetFromJsonAsync<CommentsCollectionDto>("/api/Comment/1/all"))!;
        Assert.Equal([(1L, 0L, false), (3L, 1L, true)],
            comments.Comments.OrderBy(c => c.Id).Select(c => (c.Id, c.Likes, c.IsLiked)));
    }

    [Fact]
    public async Task Many_people_can_like_the_same_movie_at_once()
    {
        List<SignedInUser> users = [_ivan, _maria];
        for (int i = 0; i < 6; i++)
            users.Add(await SignInAsync($"user{i}"));

        HttpResponseMessage[] responses = await Task.WhenAll(users.Select(u => u.Client.PostAsync(MovieLike, null)));

        Assert.All(responses, r => Assert.Equal(HttpStatusCode.OK, r.StatusCode));
        Assert.Equal(8, (await Client.GetFromJsonAsync<MovieDetailsResponseDto>("/api/Movies/1"))!.Likes);
    }

    [Theory]
    [InlineData("/api/Like/abc/movie-like")]
    [InlineData("/api/Like/abc/comment-like")]
    public async Task An_id_that_is_not_a_number_is_a_bad_request(string url)
    {
        Assert.Equal(HttpStatusCode.BadRequest, (await _ivan.Client.PostAsync(url, null)).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await _ivan.Client.DeleteAsync(url)).StatusCode);
    }

    [Fact]
    public async Task Genre_page_shows_the_likes_of_its_movies()
    {
        await _ivan.Client.PostAsync(MovieLike, null);

        MovieFromCollectionDto movie = (await _ivan.Client.GetFromJsonAsync<GenreWithMoviesDto>("/api/Genre/1"))!.Movies.Single();

        Assert.Equal((1L, true), (movie.Likes, movie.IsLiked));
    }

    [Fact]
    public async Task Director_page_shows_the_likes_of_its_movies()
    {
        await _ivan.Client.PostAsync(MovieLike, null);

        MovieFromCollectionDto movie = (await _ivan.Client.GetFromJsonAsync<DirectorWithMoviesDto>("/api/Director/1"))!.Movies.Single();

        Assert.Equal((1L, true), (movie.Likes, movie.IsLiked));
    }

    private static async Task<MovieFromCollectionDto[]> MovieEverywhereAsync(HttpClient client) =>
    [
        (await client.GetFromJsonAsync<MovieDetailsResponseDto>("/api/Movies/1"))!,
        (await client.GetFromJsonAsync<MovieCollectionResponseDto>("/api/Movies/all"))!.Movies.Single()
    ];
}
