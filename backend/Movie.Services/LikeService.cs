using Movie.Common.Exceptions;
using Movie.Data.Entities;
using Movie.Data.Repositories.Interfaces;
using Movie.Services.Interfaces;

namespace Movie.Services;

public class LikeService: ILikeService
{
    private readonly IBaseRepository<MovieLike> _movieLikeRepository;
    private readonly IBaseRepository<MovieEntity> _movieRepository;
    private readonly IBaseRepository<CommentLike> _commentLikeRepository;
    private readonly IBaseRepository<Comment> _commentRepository;
    
    public LikeService(
        IBaseRepository<MovieLike> movieLikeRepository,
        IBaseRepository<CommentLike> commentLikeRepository,
        IBaseRepository<MovieEntity> movieRepository,
        IBaseRepository<Comment> commentRepository)
    {
        _movieLikeRepository = movieLikeRepository;
        _commentLikeRepository = commentLikeRepository;
        _movieRepository = movieRepository;
        _commentRepository = commentRepository;
    }
    
    public async Task CreateMovieLikeAsync(long movieId, Guid userId)
    {
        bool movieExist = await _movieRepository
            .DoesEntityExistAsync(m => m.Id == movieId);
        
        if(!movieExist)
            throw new EntityNotFoundException("Movie was not found.");
        
        bool isMovieLikedByUser = await _movieLikeRepository
            .DoesEntityExistAsync(l => l.MovieId == movieId && l.UserId == userId);
        
        if(isMovieLikedByUser)
            throw new EntityAlreadyExistsException("Movie is already liked by user.");

        bool result = await _movieLikeRepository
            .CreateEntityAsync(new MovieLike()
            {
                MovieId = movieId,
                UserId = userId
            });
        
        if(!result)
            throw new DataPersistFail("Failed to create movie like.");
    }
    
    public async Task CreateCommentLikeAsync(long commentId, Guid userId)
    {
        bool commentExist = await _commentRepository
            .DoesEntityExistAsync(c => c.Id == commentId);
        
        if(!commentExist)
            throw new EntityNotFoundException("Comment was not found.");
        
        bool isCommentLikedByUser = await _commentLikeRepository
            .DoesEntityExistAsync(l => l.CommentId == commentId && l.UserId == userId);
        
        if(isCommentLikedByUser)
            throw new EntityAlreadyExistsException("Comment is already liked by user.");

        bool result = await _commentLikeRepository
            .CreateEntityAsync(new CommentLike()
            {
                CommentId = commentId,
                UserId = userId
            });
        
        if(!result)
            throw new DataPersistFail("Failed to create comment like.");
    }

    public async Task RemoveMovieLikeAsync(long movieId, Guid userId)
    {
        MovieLike? movieLike = (await _movieLikeRepository
            .GetAllAsync<MovieLike>(
                filter: l => l.MovieId == movieId && l.UserId == userId))
            .FirstOrDefault();
        
        if(movieLike == null)
            throw new EntityNotFoundException("Movie like was not found for the user.");
        
        bool result = await _movieLikeRepository.DeleteEntityAsync(movieLike);
            
        if(!result)
            throw new DataPersistFail("Failed to remove movie like.");
    }

    public async Task RemoveCommentLikeAsync(long commentId, Guid userId)
    {
        CommentLike? commentLike = (await _commentLikeRepository
            .GetAllAsync<CommentLike>(
                filter: l => l.CommentId == commentId && l.UserId == userId))
            .FirstOrDefault();
        
        if(commentLike == null)
            throw new EntityNotFoundException("Comment like was not found for the user.");
        
        bool result = await _commentLikeRepository.DeleteEntityAsync(commentLike);
            
        if(!result)
            throw new DataPersistFail("Failed to remove comment like.");
    }
}