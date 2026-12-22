using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

using static Movie.Common.EntitiesConstants.RefreshToken;

namespace Movie.Entities;

[Index(nameof(TokenHash), IsUnique = true)]
[Index(nameof(FamilyId))]
public class RefreshToken
{
    [Key]
    public Guid Id { get; set; }

    [Required]
    [ForeignKey(nameof(User))]
    public Guid UserId { get; set; }

    public virtual AppUser User { get; set; } = null!;

    [Required]
    [MaxLength(TokenHashMaxLength)]
    public string TokenHash { get; set; } = null!;

    [Required]
    public Guid FamilyId { get; set; }

    [Required]
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    [Required]
    public DateTime ExpiresAt { get; set; }

    [Required]
    public DateTime AbsoluteExpiresAt { get; set; }

    public DateTime? RevokedAt { get; set; }

    [ForeignKey(nameof(ReplacedByToken))]
    public Guid? ReplacedByTokenId { get; set; }

    [DeleteBehavior(DeleteBehavior.SetNull)]
    public virtual RefreshToken? ReplacedByToken { get; set; }

    [MaxLength(CreatedByIpMaxLength)] 
    public string? CreatedByIp { get; set; }
}
