using System.Linq.Expressions;
using Microsoft.EntityFrameworkCore;
using Movie.Dto.Comments;
using Movie.Data.Entities;
using Movie.Common.Exceptions;
using Movie.Data.Repositories.Interfaces;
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
    
    public async Task<CommentsCollectionDto> GetAllCommentsAsync(long movieId, int page, Guid? userId)
    {
        List<CommentDto> comments = await _commentRepository
            .GetAllAsync<CommentDto>(
                filter: c => c.MovieId == movieId && c.ParentCommentId == null,
                include: c => c
                    .Include(u => u.User)
                    .Include(r => r.Replies),
                orders: new Dictionary<Expression<Func<Comment, object>>, bool>
                {
                    [c => c.CreatedAt] = false,
                    [c => c.Id] = false
                },
                projection: c => new CommentDto()
                {
                    Id = c.Id,
                    CreatedAt = c.CreatedAt.ToString("dd-MM-yyyy"),
                    Content = c.Content,
                    Username = c.User.UserName!,
                    Likes = c.CommentLikes.Count,
                    IsLiked = c.CommentLikes.Any(l => l.UserId == userId),
                    ReplyDtos = c.Replies.Select(r => new ReplyDto()
                    {
                        Id = r.Id,
                        Content = r.Content,
                        Username = r.User.UserName!,
                        ParentCommentId = r.ParentCommentId,
                        CreatedAt = r.CreatedAt.ToString("dd-MM-yyyy"),
                        Likes = r.CommentLikes.Count,
                        IsLiked = r.CommentLikes.Any(l => l.UserId == userId)
                    }).ToList()
                },
                skip: (page - 1) * PageMaxPageSize,
                take: PageMaxPageSize
            );

        int commentsCount = await _commentRepository
            .CountAsync(c => c.MovieId == movieId && c.ParentCommentId == null);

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
            throw new EntityNotFoundException("Movie.Api was not found!");
        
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

    public async Task DeleteCommentAsync(long commentId, Guid userId)
    {
        Comment? comment = await _commentRepository
            .GetEntityByIdAsync<long, Comment>(
                commentId,
                include: c => c.Include(r => r.Replies),
                asNoTracking: false);

        if (comment == null || comment.UserId != userId)
            throw new EntityNotFoundException("Comment was not found!");

        if (comment.Replies.Count > 0)
        {
            bool repliesDeleted = await _commentRepository
                .BulkDeleteEntitiesAsync(comment.Replies);

            if (!repliesDeleted)
                throw new DataPersistFail("Replies were not deleted!");
        }

        bool deleted = await _commentRepository.DeleteEntityAsync(comment);

        if (!deleted)
            throw new DataPersistFail("Comment was not deleted!");
    }

    public async Task CreateReplyAsync(CreateReplyDto replyDto, Guid userId)
    {
        Comment? parent = await _commentRepository
            .GetEntityByIdAsync<long, Comment>(
                replyDto.ParentCommentId,
                asSplitQuery: false
            );

        if (parent == null || parent.ParentCommentId != null)
            throw new EntityNotFoundException("Parent comment was not found!");

        Comment newReply = new Comment()
        {
            Content = replyDto.Content,
            MovieId = parent.MovieId,
            ParentCommentId = replyDto.ParentCommentId,
            UserId = userId
        };

        bool result = await _commentRepository.CreateEntityAsync(newReply);

        if(!result)
            throw new DataPersistFail("Reply was not created!");
    }
}