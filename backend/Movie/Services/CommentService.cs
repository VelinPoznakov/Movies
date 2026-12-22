using System.Linq.Expressions;
using Microsoft.EntityFrameworkCore;
using Movie.Dtos.Comments;
using Movie.Entities;
using Movie.Exceptions;
using Movie.Repositories.Interfaces;
using Movie.Services.Interfaces;
using static Movie.Common.ApplicationConstans;

namespace Movie.Services;

public class CommentService: ICommentService
{
    private readonly IBaseRepository<Comment> _commentRepository;
    private readonly IBaseRepository<MovieEntity> _movieRepository;
    
    public CommentService(IBaseRepository<Comment> commentRepository, IBaseRepository<MovieEntity> movieRepository)
    {
        _commentRepository = commentRepository;
        _movieRepository = movieRepository;
    }
    
    public async Task<CommentsCollectionDto> GetAllCommentsAsync(long movieId, int page)
    {
        List<CommentDto> comments = await _commentRepository
            .GetAllAsync<CommentDto>(
                filter: c => c.MovieId == movieId,
                include: c => c
                    .Include(u => u.User),
                orders: new Dictionary<Expression<Func<Comment, object>>, bool>
                {
                    [c => c.CreatedAt] = false
                },
                projection: c => new CommentDto()
                {
                    Id = c.Id,
                    CreatedAt = c.CreatedAt.ToString("dd-MM-yyyy"),
                    Content = c.Content,
                    Username = c.User.UserName!
                },
                skip: (page - 1) * PageMaxPageSize,
                take: PageMaxPageSize
            );

        int commentsCount = await _commentRepository
            .CountAsync(c => c.MovieId == movieId);

        return new CommentsCollectionDto()
        {
            Comments = comments,
            Page = page,
            TotalPages = (int)Math.Ceiling((double)commentsCount / PageMaxPageSize)
        };
    }

    public async Task<SingleCommentDto> GetCommentAsync(long commentId)
    {
        SingleCommentDto? comment = await _commentRepository
            .GetEntityByIdAsync(
                commentId,
                projection: c => new SingleCommentDto()
                {
                    CommentId = c.Id,
                    Content = c.Content
                },
                asSplitQuery: false
            );

        if (comment == null)
            throw new EntityNotFoundException("Entity was not found!");

        return comment;
    }

    public async Task CreateCommentAsync(CreateCommentDto commentDto, Guid userId)
    {
        bool movieExist = await _movieRepository
            .DoesEntityExistAsync(m => m.Id == commentDto.MovieId);
        
        if(!movieExist)
            throw new EntityNotFoundException("Movie was not found!");
        
        Comment comment = new Comment()
        {
            Content = commentDto.Content,
            MovieId = commentDto.MovieId,
            UserId = userId
        };
        
        bool result = await _commentRepository.CreateEntityAsync(comment);
        
        if(!result)
            throw new DataPersistFail("Comment was not created!");
    }

    public async Task EditCommentAsync(EditCommentDto commentDto, Guid userId)
    {
        Comment? comment = await _commentRepository
            .GetEntityByIdAsync<long, Comment>(
                commentDto.CommentId,
                asSplitQuery: false
            );
        
        if(comment == null)
            throw new EntityNotFoundException("Comment was not found!");
        
        if(comment.UserId != userId)
            throw new UnauthorizedAccessException("You are not authorized to edit this comment!");
        
        comment.Content = commentDto.Content;
        comment.ModifiedAt = DateTime.UtcNow;
        
        bool result = await _commentRepository.UpdateEntityAsync(comment);
        
        if(!result)
            throw new DataPersistFail("Comment was not updated!");
    }

    public async Task DeleteCommentAsync(long commentId)
    {
        Comment? comment = await _commentRepository
            .GetEntityByIdAsync<long, Comment>(
                commentId,
                include: c => c
                    .Include(r => r.ParentComment),
                asNoTracking: false
            );
        
        if(comment == null)
            throw new EntityNotFoundException("Comment was not found!");

        if (comment.ParentComment == null)
        {
            bool singleDeleteResult = await _commentRepository
                .DeleteEntityAsync(comment);
            
            if(!singleDeleteResult)
                throw new DataPersistFail("Comment was not deleted!");
            
            return;
        }

        bool bulkDeleteResult = await _commentRepository
            .BulkDeleteEntitiesAsync(comment.Replies);

        if(!bulkDeleteResult)
            throw new DataPersistFail("Replies were not deleted!");
        
        bool commentDeleteResult = await _commentRepository
            .DeleteEntityAsync(comment);
        
        if(!commentDeleteResult)
            throw new DataPersistFail("Comment was not deleted!");
    }

    public async Task CreateReplyAsync(CreateReplyDto replyDto, Guid userId)
    {
        bool parentComment = await _commentRepository
            .DoesEntityExistAsync(c => c.Id == replyDto.ParentCommentId);
        
        if(!parentComment)
            throw new EntityNotFoundException("Parent comment was not found!");
        
        Comment newReply = new Comment()
        {
            Content = replyDto.Content,
            MovieId = replyDto.MovieId,
            ParentCommentId = replyDto.ParentCommentId,
            UserId = userId
        };
        
        bool result = await _commentRepository.CreateEntityAsync(newReply);
        
        if(!result)
            throw new DataPersistFail("Reply was not created!");
    }
}