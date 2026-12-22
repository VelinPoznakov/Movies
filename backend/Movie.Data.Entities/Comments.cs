using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

using static Movie.Common.Comment;

namespace Movie.Data.Entities
{
    [Index(nameof(MovieId), nameof(ParentCommentId), nameof(CreatedAt), nameof(Id),
        IsDescending = new[] { false, false, true, true })]
    public class Comment: BaseEntity
    {
        [Required]
        [MaxLength(ContentMaxLength)]
        public string Content { get; set; } = null!;

        [ForeignKey(nameof(Movie))]
        public long MovieId { get; set; }
        public virtual MovieEntity Movie { get; set; } = null!;

        [ForeignKey(nameof(User))]
        public Guid UserId { get; set; }
        public virtual AppUser User { get; set; } = null!;

        [ForeignKey(nameof(ParentComment))]
        public long? ParentCommentId { get; set; }

        [InverseProperty(nameof(Replies))]
        public virtual Comment? ParentComment { get; set; }

        [InverseProperty(nameof(ParentComment))]
        public virtual ICollection<Comment> Replies { get; set; }
            = new List<Comment>();
        
        public virtual ICollection<CommentLike> CommentLikes { get; set; }
            = new List<CommentLike>();
    }
}
