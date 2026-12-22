using Microsoft.EntityFrameworkCore;
using Movie.Common.Exceptions;
using Movie.Data.Entities;
using Movie.Dto.Comments;
using Movie.Services;
using Movie.Tests.Support;

namespace Movie.Tests.Services;

public class CommentServiceTests(TestDatabase database) : DatabaseTest(database)
{
    private readonly AppUser _ivan = TestData.User("ivan");
    private readonly AppUser _maria = TestData.User("maria");
    private readonly MovieEntity _movie = TestData.Movie();

    private CommentService Service => new(Repository<Comment>(), Repository<MovieEntity>());

    public override async Task InitializeAsync()
    {
        await base.InitializeAsync();
        await Database.SeedAsync(_ivan, _maria, _movie);
    }

    [Fact]
    public async Task List_shows_newest_first_with_replies_under_their_comment()
    {
        long older = await AddAsync(_ivan, "Older one", at: TestData.Day);
        await AddAsync(_maria, "Newer one", at: TestData.Day.AddDays(1));
        await AddAsync(_maria, "A reply", parent: older);

        CommentsCollectionDto list = await Service.GetAllCommentsAsync(_movie.Id, 1);

        Assert.Equal(["Newer one", "Older one"], list.Comments.Select(c => c.Content));
        CommentDto withReply = list.Comments[1];
        Assert.Equal(("ivan", "17-05-2024"), (withReply.Username, withReply.CreatedAt));
        ReplyDto reply = Assert.Single(withReply.ReplyDtos);
        Assert.Equal(("A reply", "maria", older), (reply.Content, reply.Username, reply.ParentCommentId));
    }

    [Fact]
    public async Task List_pages_and_counts_only_top_level_comments_of_the_movie()
    {
        MovieEntity other = TestData.Movie("Other");
        await Database.SeedAsync(other);
        await AddAsync(_ivan, "On another movie", movieId: other.Id);

        long first = 0;
        for (int i = 0; i < 21; i++)
            first = await AddAsync(_ivan, $"Comment {i}");
        await AddAsync(_ivan, "Reply", parent: first);

        CommentsCollectionDto page = await Service.GetAllCommentsAsync(_movie.Id, 1);

        Assert.Equal((20, 1, 2), (page.Comments.Count, page.Page, page.TotalPages));
    }

    [Fact]
    public async Task Get_returns_the_comment_or_throws()
    {
        long id = await AddAsync(_ivan, "Hello there");

        Assert.Equal("Hello there", (await Service.GetCommentAsync(id)).Content);
        await Assert.ThrowsAsync<EntityNotFoundException>(() => Service.GetCommentAsync(99));
    }

    [Fact]
    public async Task Create_saves_the_comment_for_that_user_and_movie()
    {
        await Service.CreateCommentAsync(new CreateCommentDto { Content = "Great movie!", MovieId = _movie.Id }, _ivan.Id);

        Comment saved = Assert.Single(await SavedAsync());
        Assert.Equal(("Great movie!", _movie.Id, _ivan.Id), (saved.Content, saved.MovieId, saved.UserId));
        Assert.Null(saved.ParentCommentId);
        Assert.Equal(DateTime.UtcNow, saved.CreatedAt, TimeSpan.FromMinutes(1));
    }

    [Fact]
    public async Task Create_on_a_missing_movie_throws_and_saves_nothing()
    {
        await Assert.ThrowsAsync<EntityNotFoundException>(() =>
            Service.CreateCommentAsync(new CreateCommentDto { Content = "Great movie!", MovieId = 99 }, _ivan.Id));

        Assert.Empty(await SavedAsync());
    }

    [Fact]
    public async Task Reply_goes_to_the_parents_movie_whatever_movie_was_sent()
    {
        long parent = await AddAsync(_ivan, "Parent");

        await Service.CreateReplyAsync(
            new CreateReplyDto { Content = "I agree", ParentCommentId = parent, MovieId = 999 }, _maria.Id);

        Comment reply = (await SavedAsync()).Single(c => c.ParentCommentId == parent);
        Assert.Equal((_movie.Id, _maria.Id), (reply.MovieId, reply.UserId));
    }

    [Fact]
    public async Task Reply_to_a_missing_comment_throws()
        => await Assert.ThrowsAsync<EntityNotFoundException>(() =>
            Service.CreateReplyAsync(new CreateReplyDto { Content = "I agree", ParentCommentId = 99 }, _ivan.Id));

    [Fact]
    public async Task Edit_changes_the_text_and_the_modified_date_only()
    {
        long id = await AddAsync(_ivan, "Before");

        await Service.EditCommentAsync(new EditCommentDto { CommentId = id, Content = "After" }, _ivan.Id);

        Comment saved = Assert.Single(await SavedAsync());
        Assert.Equal("After", saved.Content);
        Assert.Equal(TestData.Day, saved.CreatedAt);
        Assert.Equal(_ivan.Id, saved.UserId);
        Assert.Equal(DateTime.UtcNow, saved.ModifiedAt, TimeSpan.FromMinutes(1));
    }

    [Fact]
    public async Task Edit_by_someone_else_is_refused()
    {
        long id = await AddAsync(_ivan, "Mine");

        await Assert.ThrowsAsync<UnauthorizedAccessException>(() =>
            Service.EditCommentAsync(new EditCommentDto { CommentId = id, Content = "Hacked" }, _maria.Id));

        Assert.Equal("Mine", Assert.Single(await SavedAsync()).Content);
    }

    [Fact]
    public async Task Edit_of_a_missing_comment_throws()
        => await Assert.ThrowsAsync<EntityNotFoundException>(() =>
            Service.EditCommentAsync(new EditCommentDto { CommentId = 99, Content = "Hello" }, _ivan.Id));

    [Fact]
    public async Task Delete_removes_the_comment_and_all_its_replies_but_nothing_else()
    {
        long id = await AddAsync(_ivan, "Delete me");
        await AddAsync(_maria, "Reply 1", parent: id);
        await AddAsync(_ivan, "Reply 2", parent: id);
        await AddAsync(_maria, "Keep me");

        await Service.DeleteCommentAsync(id, _ivan.Id);

        Assert.Equal("Keep me", Assert.Single(await SavedAsync()).Content);
    }

    [Fact]
    public async Task Deleting_a_reply_keeps_the_parent()
    {
        long parent = await AddAsync(_ivan, "Parent");
        long reply = await AddAsync(_maria, "Reply", parent: parent);

        await Service.DeleteCommentAsync(reply, _maria.Id);

        Assert.Equal("Parent", Assert.Single(await SavedAsync()).Content);
    }

    [Fact]
    public async Task Delete_by_someone_else_is_refused()
    {
        long id = await AddAsync(_ivan, "Mine");

        await Assert.ThrowsAsync<EntityNotFoundException>(() => Service.DeleteCommentAsync(id, _maria.Id));

        Assert.Single(await SavedAsync());
    }

    [KnownBugFact("Users can reply to a reply, but then the first comment cannot be deleted: the database refuses it and the user gets a 500.")]
    public async Task Delete_works_when_a_reply_has_its_own_reply()
    {
        long id = await AddAsync(_ivan, "Comment");
        long reply = await AddAsync(_maria, "Reply", parent: id);
        await AddAsync(_ivan, "Reply to the reply", parent: reply);

        await Service.DeleteCommentAsync(id, _ivan.Id);

        Assert.Empty(await SavedAsync());
    }

    private async Task<long> AddAsync(AppUser user, string content, long? parent = null, long? movieId = null, DateTime? at = null)
    {
        Comment comment = new()
        {
            UserId = user.Id,
            MovieId = movieId ?? _movie.Id,
            Content = content,
            ParentCommentId = parent,
            CreatedAt = at ?? TestData.Day
        };
        await Database.SeedAsync(comment);
        return comment.Id;
    }

    private Task<List<Comment>> SavedAsync() => Database.QueryAsync(db => db.Comments.AsNoTracking().ToListAsync());
}
