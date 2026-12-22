namespace Movie.Services.Interfaces;

public interface ILikeService
{
    Task CreateMovieLikeAsync(long movieId, Guid userId);
    Task CreateCommentLikeAsync(long commentId, Guid userId);
    Task RemoveMovieLikeAsync(long movieId, Guid userId);
    Task RemoveCommentLikeAsync(long commentId, Guid userId);
}