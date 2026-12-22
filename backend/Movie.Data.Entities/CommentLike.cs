using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace Movie.Data.Entities;

[Index(nameof(CommentId), nameof(UserId), IsUnique = true)]
public class CommentLike: BaseLike
{
    [Required]
    [ForeignKey(nameof(Comment))]
    public long CommentId { get; set; }
    
    [Required]
    [DeleteBehavior(DeleteBehavior.Cascade)]
    public virtual Comment Comment { get; set; } = null!;
    
}