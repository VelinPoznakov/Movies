using Movie.Dtos.Comments;

namespace Movie.Services.Interfaces;

public interface ICommentService
{
    Task<CommentsCollectionDto> GetAllCommentsAsync(long movieId, int page);
    
    Task<SingleCommentDto> GetCommentAsync(long commentId);
    
    Task CreateCommentAsync(CreateCommentDto commentDto, Guid userId);
    
    Task EditCommentAsync(EditCommentDto commentDto, Guid userId);
    
    Task DeleteCommentAsync(long commentId, Guid userId);
    
    Task CreateReplyAsync(CreateReplyDto replyDto, Guid userId);
}