using Microsoft.EntityFrameworkCore;
using Movie.Data.Entities;
using Movie.Services;
using Movie.Tests.Support;

namespace Movie.Tests.Data;

/// <summary>Likes belong to their movie, comment and user: they are deleted together with them, never the other way round.</summary>
public class LikeRulesTests(TestDatabase database) : DatabaseTest(database)
{
    private readonly AppUser _ivan = TestData.User("ivan");
    private readonly AppUser _maria = TestData.User("maria");
    private readonly MovieEntity _movie = TestData.Movie("Heat");
    private readonly MovieEntity _otherMovie = TestData.Movie("Ali");
    private Comment _comment = null!;

    // Maria wrote the comment. Both users like the movie and the comment, and Ivan likes another movie.
    public override async Task InitializeAsync()
    {
        await base.InitializeAsync();
        _comment = TestData.Comment(_movie, _maria);
        await Database.SeedAsync(
            TestData.Like(_movie, _ivan), TestData.Like(_movie, _maria), TestData.Like(_otherMovie, _ivan),
            TestData.Like(_comment, _ivan), TestData.Like(_comment, _maria));
    }

    [Fact]
    public async Task Deleting_a_movie_deletes_its_likes_and_the_likes_of_its_comments()
    {
        await Context.Movies.Where(m => m.Id == _movie.Id).ExecuteDeleteAsync();

        Assert.Equal(_otherMovie.Id, (await Context.MovieLikes.SingleAsync()).MovieId);
        Assert.Equal(0, await Context.CommentLikes.CountAsync());
        Assert.Equal(2, await Context.Users.CountAsync());
    }

    [Fact]
    public async Task Deleting_a_user_deletes_only_their_likes()
    {
        await Context.Users.Where(u => u.Id == _ivan.Id).ExecuteDeleteAsync();

        Assert.Equal(_maria.Id, (await Context.MovieLikes.SingleAsync()).UserId);
        Assert.Equal(_maria.Id, (await Context.CommentLikes.SingleAsync()).UserId);
        Assert.Equal(2, await Context.Movies.CountAsync());
        Assert.Equal(1, await Context.Comments.CountAsync());
    }

    [Fact]
    public async Task Deleting_a_comment_through_the_service_deletes_its_likes()
    {
        await new CommentService(Repository<Comment>(), Repository<MovieEntity>()).DeleteCommentAsync(_comment.Id, _maria.Id);

        Assert.Equal(0, await Context.CommentLikes.CountAsync());
        Assert.Equal(3, await Context.MovieLikes.CountAsync());
        Assert.Equal(2, await Context.Users.CountAsync());
    }

    [Fact]
    public async Task Deleting_likes_keeps_the_movies_users_and_comments()
    {
        await Repository<MovieLike>().BulkDeleteEntitiesAsync(await Context.MovieLikes.ToListAsync());
        await Repository<CommentLike>().BulkDeleteEntitiesAsync(await Context.CommentLikes.ToListAsync());

        Assert.Equal((0, 0), (await Context.MovieLikes.CountAsync(), await Context.CommentLikes.CountAsync()));
        Assert.Equal(2, await Context.Movies.CountAsync());
        Assert.Equal(2, await Context.Users.CountAsync());
        Assert.Equal(1, await Context.Comments.CountAsync());
    }

    [Fact]
    public async Task A_user_can_like_the_same_thing_only_once()
    {
        await Assert.ThrowsAsync<DbUpdateException>(() =>
            Database.SeedAsync(new MovieLike { MovieId = _movie.Id, UserId = _ivan.Id }));
        await Assert.ThrowsAsync<DbUpdateException>(() =>
            Database.SeedAsync(new CommentLike { CommentId = _comment.Id, UserId = _ivan.Id }));
    }
}
