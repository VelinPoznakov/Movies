using System.Net;
using System.Net.Http.Json;
using Microsoft.EntityFrameworkCore;
using Movie.Data.Entities;
using Movie.Dto.Comments;
using Movie.Tests.Support;

namespace Movie.Tests.Api;

public class CommentApiTests(MovieApiFactory factory) : ApiTest(factory)
{
    private SignedInUser _ivan = null!;

    public override async Task InitializeAsync()
    {
        await base.InitializeAsync();
        await Database.SeedAsync(TestData.Movie());
        _ivan = await SignInAsync("ivan");
    }

    [Fact]
    public async Task A_comment_can_be_written_read_edited_answered_and_deleted()
    {
        Assert.Equal(HttpStatusCode.OK, (await CreateAsync(_ivan, "First!")).StatusCode);
        Assert.Equal("First!", (await _ivan.Client.GetFromJsonAsync<SingleCommentDto>("/api/Comment/1"))!.Content);

        Assert.Equal(HttpStatusCode.OK, (await EditAsync(_ivan, 1, 1, "Edited")).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await ReplyAsync(_ivan, 1, "Thanks")).StatusCode);

        CommentDto shown = Assert.Single((await ListAsync()).Comments);
        Assert.Equal(("Edited", "ivan"), (shown.Content, shown.Username));
        Assert.Equal("Thanks", Assert.Single(shown.ReplyDtos).Content);

        Assert.Equal(HttpStatusCode.OK, (await _ivan.Client.DeleteAsync("/api/Comment/1/delete")).StatusCode);
        Assert.Empty((await ListAsync()).Comments);
    }

    [Fact]
    public async Task Visitors_can_read_the_list_but_nothing_else()
    {
        await CreateAsync(_ivan, "Hello");
        SignedInUser visitor = new(Client, Guid.Empty, "", "");

        Assert.Single((await ListAsync()).Comments);
        HttpResponseMessage[] refused =
        [
            await Client.GetAsync("/api/Comment/1"),
            await CreateAsync(visitor, "Hello"),
            await ReplyAsync(visitor, 1, "Hello"),
            await EditAsync(visitor, 1, 1, "Hello"),
            await Client.DeleteAsync("/api/Comment/1/delete")
        ];
        Assert.All(refused, r => Assert.Equal(HttpStatusCode.Unauthorized, r.StatusCode));
    }

    [Fact]
    public async Task Users_cannot_change_each_others_comments()
    {
        await CreateAsync(_ivan, "This is mine");
        SignedInUser maria = await SignInAsync("maria");

        Assert.Equal(HttpStatusCode.BadRequest, (await EditAsync(maria, 1, 1, "Hacked")).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await maria.Client.DeleteAsync("/api/Comment/1/delete")).StatusCode);

        Assert.Equal("This is mine", Assert.Single((await ListAsync()).Comments).Content);
    }

    [Theory]
    [InlineData(4, HttpStatusCode.BadRequest)]
    [InlineData(5, HttpStatusCode.OK)]
    [InlineData(1000, HttpStatusCode.OK)]
    [InlineData(1001, HttpStatusCode.BadRequest)]
    public async Task Text_must_be_5_to_1000_characters(int length, HttpStatusCode expected)
        => Assert.Equal(expected, (await CreateAsync(_ivan, new string('a', length))).StatusCode);

    [Fact]
    public async Task Text_is_kept_exactly_as_written()
    {
        const string text = "Страхотен филм! 🎬 '; DROP TABLE \"Comments\"; -- <b>x</b>";

        await CreateAsync(_ivan, text);

        Assert.Equal(text, Assert.Single((await ListAsync()).Comments).Content);
    }

    [Fact]
    public async Task Missing_movies_and_comments_are_bad_requests()
    {
        HttpResponseMessage[] responses =
        [
            await _ivan.Client.PostAsJsonAsync("/api/Comment/create", new CreateCommentDto { Content = "Hello", MovieId = 99 }),
            await ReplyAsync(_ivan, 99, "Hello"),
            await EditAsync(_ivan, 99, 99, "Hello"),
            await _ivan.Client.GetAsync("/api/Comment/99"),
            await _ivan.Client.DeleteAsync("/api/Comment/99/delete")
        ];

        Assert.All(responses, r => Assert.Equal(HttpStatusCode.BadRequest, r.StatusCode));
    }

    [KnownBugFact("PUT /api/Comment/{id}/edit ignores the id in the address and edits the CommentId from the body.")]
    public async Task Edit_changes_the_comment_from_the_address()
    {
        await CreateAsync(_ivan, "First");
        await CreateAsync(_ivan, "Second");

        await EditAsync(_ivan, urlId: 1, bodyId: 2, "Changed");

        Assert.Equal("Second", await Database.QueryAsync(db => db.Comments.Where(c => c.Id == 2).Select(c => c.Content).SingleAsync()));
    }

    private Task<HttpResponseMessage> CreateAsync(SignedInUser user, string content)
        => user.Client.PostAsJsonAsync("/api/Comment/create", new CreateCommentDto { Content = content, MovieId = 1 });

    private Task<HttpResponseMessage> ReplyAsync(SignedInUser user, long parent, string content)
        => user.Client.PostAsJsonAsync("/api/Comment/reply",
            new CreateReplyDto { Content = content, MovieId = 1, ParentCommentId = parent });

    private Task<HttpResponseMessage> EditAsync(SignedInUser user, long urlId, long bodyId, string content)
        => user.Client.PutAsJsonAsync($"/api/Comment/{urlId}/edit",
            new EditCommentDto { CommentId = bodyId, Content = content, MovieId = 1 });

    private async Task<CommentsCollectionDto> ListAsync()
        => (await Client.GetFromJsonAsync<CommentsCollectionDto>("/api/Comment/1/all"))!;
}
