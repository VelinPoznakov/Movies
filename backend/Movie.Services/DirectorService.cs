using System.Linq.Expressions;
using Movie.Dto.Director;
using Movie.Dto.Movies;
using Movie.Data.Entities;
using Movie.Common.Exceptions;
using Movie.Data.Repositories.Interfaces;
using Movie.Services.Interfaces;

using static Movie.Common.ApplicationConstans;

namespace Movie.Services;

public class DirectorService: IDirectorService
{
    private readonly IBaseRepository<Director> _directorRepository;

    public DirectorService(IBaseRepository<Director> directorRepository)
    {
        _directorRepository = directorRepository;
    }

    public async Task<DirectorCollectionDto> GetAllDirectorsAsync(int page)
    {
        List<DirectorDto> directorDtos = await _directorRepository
            .GetAllAsync(
                orders: new Dictionary<Expression<Func<Director, object>>, bool>()
                {
                    [d => d.Name] = true,
                    [d => d.Id] = true
                },
                projection: d => new DirectorDto
                {
                    Id = d.Id,
                    Name = d.Name,
                    ProfilePath = d.ProfilePath
                },
                skip: (page - 1) * PageMaxPageSize,
                take: PageMaxPageSize
            );

        int count = await _directorRepository
            .CountAsync();

        return new DirectorCollectionDto()
        {
            Directors = directorDtos,
            Page = page,
            TotalPages = (int)Math.Ceiling((double)count / PageMaxPageSize),
        };
    }

    public async Task<DirectorWithMoviesDto> GetDirectorDetailsWithMoviesAsync(long id, int page, Guid? userId)
    {
        DirectorWithMoviesDto? directorWithMoviesDto = await _directorRepository
            .GetEntityByIdAsync<long, DirectorWithMoviesDto>(
                id,
                projection: d => new DirectorWithMoviesDto()
                {
                    Id = d.Id,
                    Name = d.Name,
                    ProfilePath = d.ProfilePath,
                    Page = page,
                    TotalPages = (d.MoviesDirectors.Count() + PageMaxPageSize - 1) / PageMaxPageSize,
                    Movies = d.MoviesDirectors
                        .OrderByDescending(md => md.MovieEntity.Ratings.Average(r => (double?)r.Value) ?? 0)
                        .ThenByDescending(md => md.MovieEntity.Views)
                        .ThenBy(md => md.MovieEntity.Title)
                        .ThenBy(md => md.MovieEntity.CreatedAt)
                        .ThenByDescending(md => md.MovieId)
                        .Select(md => new MovieFromCollectionDto()
                        {
                            Id = md.MovieId,
                            Title = md.MovieEntity.Title,
                            TimeLong = md.MovieEntity.TimeLong,
                            MovieStatus = md.MovieEntity.Status.ToString(),
                            PosterUrl = md.MovieEntity.PosterBlobName,
                            Rating = md.MovieEntity.Ratings.Any() ? md.MovieEntity.Ratings.Average(r => r.Value) : 0,
                            Views = md.MovieEntity.Views,
                            Likes = md.MovieEntity.MovieLikes.Count,
                            IsLiked = md.MovieEntity.MovieLikes.Any(l => l.UserId == userId),
                        })
                        .Skip((page - 1) * PageMaxPageSize)
                        .Take(PageMaxPageSize)
                        .ToList()
                }
            );

        if (directorWithMoviesDto == null)
            throw new EntityNotFoundException("Entity was not found!");

        return directorWithMoviesDto;
    }
}
