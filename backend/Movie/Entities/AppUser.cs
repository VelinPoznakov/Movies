using Microsoft.AspNetCore.Identity;

namespace Movie.Entities
{
    public class AppUser: IdentityUser<Guid>
    {
        
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
        public DateTime LastUpdatedAt { get; set; } = DateTime.UtcNow;
        public DateTime? LastLogInAt { get; set; }
        
        public virtual ICollection<MovieEntity> Movies { get; set; } 
            = new List<MovieEntity>();
        
        public virtual ICollection<Comment> Comments { get; set; } 
            = new List<Comment>();
        
        public virtual ICollection<RefreshToken> RefreshTokens { get; set; }
            = new List<RefreshToken>();
    }
}