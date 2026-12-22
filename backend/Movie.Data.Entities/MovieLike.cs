using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace Movie.Data.Entities;

[Index(nameof(MovieId), nameof(UserId), IsUnique = true)]
public class MovieLike: BaseLike
{
    [Required]
    [ForeignKey(nameof(Movie))]
    public long MovieId { get; set; }
    
    [Required]
    [DeleteBehavior(DeleteBehavior.Cascade)]
    public virtual MovieEntity Movie { get; set; } = null!;
}