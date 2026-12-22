using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace Movie.Data.Entities;

public abstract class BaseLike
{
    [Key]
    public Guid Id { get; set; }
    
    [Required]
    [ForeignKey(nameof(User))]
    public Guid UserId { get; set; }
    
    [Required]
    [DeleteBehavior(DeleteBehavior.Cascade)]
    public virtual AppUser User { get; set; } = null!;
    
    [Required]
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}