using Microsoft.EntityFrameworkCore;
using Movie.Common.Exceptions;
using Movie.Data;
using Movie.Data.Entities;
using Movie.Data.Repositories;
using Movie.Services;
using Movie.Tests.Support;

namespace Movie.Tests.Services;

public class LikeServiceTests(TestDatabase database) : DatabaseTest(database)
{
    private readonly AppUser _ivan = TestData.User("ivan");
    private readonly AppUser _maria = TestData.User("maria");
    private readonly MovieEntity _movie = TestData.Movie("Heat");
    private Comment _comment = null!;
    private Comment _reply = null!;

    private LikeService Service => ServiceFor(Context);

    public override async Task InitializeAsync()
    {
        await base.InitializeAsync();
        _comment = TestData.Comment(_movie, _maria);
        _reply = TestData.Comment(_movie, _ivan, "I agree", _comment);
        await Database.SeedAsync(_ivan, _reply);
    }

    // ---- movies ----

    [Fact]
    public async Task Liking_a_movie_saves_who_and_when()
    {
        await Service.CreateMovieLikeAsync(_movie.Id, _ivan.Id);

        MovieLike like = Assert.Single(await MovieLikesAsync());
        Assert.Equal((_movie.Id, _ivan.Id), (like.MovieId, like.UserId));
        Assert.Equal(DateTime.UtcNow, like.CreatedAt, TimeSpan.FromMinutes(1));
    }

    [Fact]
    public async Task Liking_a_movie_twice_is_refused_and_keeps_one_like()
    {
        await Service.CreateMovieLikeAsync(_movie.Id, _ivan.Id);

        await Assert.ThrowsAsync<EntityAlreadyExistsException>(() => Service.CreateMovieLikeAsync(_movie.Id, _ivan.Id));

        Assert.Single(await MovieLikesAsync());
    }

    [Fact]
    public async Task Removing_a_movie_like_removes_only_that_users_like()
    {
        await Service.CreateMovieLikeAsync(_movie.Id, _ivan.Id);
        await Service.CreateMovieLikeAsync(_movie.Id, _maria.Id);

        await InNewRequestAsync(s => s.RemoveMovieLikeAsync(_movie.Id, _ivan.Id));

        Assert.Equal(_maria.Id, Assert.Single(await MovieLikesAsync()).UserId);
        Assert.Equal(1, await Database.QueryAsync(db => db.Movies.CountAsync()));
    }

    [Fact]
    public async Task A_movie_can_be_liked_again_after_removing_the_like()
    {
        await InNewRequestAsync(s => s.CreateMovieLikeAsync(_movie.Id, _ivan.Id));
        await InNewRequestAsync(s => s.RemoveMovieLikeAsync(_movie.Id, _ivan.Id));
        await InNewRequestAsync(s => s.CreateMovieLikeAsync(_movie.Id, _ivan.Id));

        Assert.Single(await MovieLikesAsync());
    }

    [Fact]
    public async Task A_movie_that_is_missing_or_not_liked_is_not_found()
    {
        await Service.CreateMovieLikeAsync(_movie.Id, _maria.Id);

        await Assert.ThrowsAsync<EntityNotFoundException>(() => Service.CreateMovieLikeAsync(99, _ivan.Id));
        await Assert.ThrowsAsync<EntityNotFoundException>(() => Service.RemoveMovieLikeAsync(99, _ivan.Id));
        await Assert.ThrowsAsync<EntityNotFoundException>(() => Service.RemoveMovieLikeAsync(_movie.Id, _ivan.Id));

        Assert.Single(await MovieLikesAsync());
    }

    [Fact]
    public async Task The_same_like_sent_many_times_at_once_is_saved_once()
    {
        // The losing requests may fail; the user accepted that. The data must stay correct.
        await Task.WhenAll(Enumerable.Range(0, 10)
            .Select(_ => Record.ExceptionAsync(() => InNewRequestAsync(s => s.CreateMovieLikeAsync(_movie.Id, _ivan.Id)))));

        Assert.Single(await MovieLikesAsync());
    }

    // ---- comments ----

    [Fact]
    public async Task Comments_and_replies_can_be_liked_by_several_users()
    {
        await Service.CreateCommentLikeAsync(_comment.Id, _ivan.Id);
        await Service.CreateCommentLikeAsync(_comment.Id, _maria.Id);
        await Service.CreateCommentLikeAsync(_reply.Id, _ivan.Id);

        List<CommentLike> likes = await CommentLikesAsync();
        Assert.Equal(2, likes.Count(l => l.CommentId == _comment.Id));
        Assert.Equal(_ivan.Id, Assert.Single(likes, l => l.CommentId == _reply.Id).UserId);
    }

    [Fact]
    public async Task Liking_a_comment_twice_is_refused_and_keeps_one_like()
    {
        await Service.CreateCommentLikeAsync(_comment.Id, _ivan.Id);

        await Assert.ThrowsAsync<EntityAlreadyExistsException>(() => Service.CreateCommentLikeAsync(_comment.Id, _ivan.Id));

        Assert.Single(await CommentLikesAsync());
    }

    [Fact]
    public async Task Removing_a_comment_like_removes_only_that_users_like()
    {
        await Service.CreateCommentLikeAsync(_comment.Id, _ivan.Id);
        await Service.CreateCommentLikeAsync(_comment.Id, _maria.Id);

        await InNewRequestAsync(s => s.RemoveCommentLikeAsync(_comment.Id, _ivan.Id));

        Assert.Equal(_maria.Id, Assert.Single(await CommentLikesAsync()).UserId);
        Assert.Equal(2, await Database.QueryAsync(db => db.Comments.CountAsync()));
    }

    [Fact]
    public async Task A_comment_that_is_missing_or_not_liked_is_not_found()
    {
        await Assert.ThrowsAsync<EntityNotFoundException>(() => Service.CreateCommentLikeAsync(99, _ivan.Id));
        await Assert.ThrowsAsync<EntityNotFoundException>(() => Service.RemoveCommentLikeAsync(99, _ivan.Id));
        await Assert.ThrowsAsync<EntityNotFoundException>(() => Service.RemoveCommentLikeAsync(_comment.Id, _ivan.Id));

        Assert.Empty(await CommentLikesAsync());
    }

    private static LikeService ServiceFor(MovieDbContext context) => new(
        new BaseRepository<MovieLike>(context), new BaseRepository<CommentLike>(context),
        new BaseRepository<MovieEntity>(context), new BaseRepository<Comment>(context));

    // Every request has its own context, so nothing is remembered from the previous one.
    private async Task InNewRequestAsync(Func<LikeService, Task> action)
    {
        await using MovieDbContext context = Database.NewContext();
        await action(ServiceFor(context));
    }

    private Task<List<MovieLike>> MovieLikesAsync() => Database.QueryAsync(db => db.MovieLikes.AsNoTracking().ToListAsync());

    private Task<List<CommentLike>> CommentLikesAsync() => Database.QueryAsync(db => db.CommentLikes.AsNoTracking().ToListAsync());
}
