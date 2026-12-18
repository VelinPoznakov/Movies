using System.ComponentModel.DataAnnotations;

using static Movie.Common.EntitiesConstants.Comment;

namespace Movie.Dtos.Comments;

public class CreateCommentDto
{
    [Required]
    [StringLength(ContentMaxLength, MinimumLength = ContentMinLength)]
    public string Content { get; set; } = null!;
    
    [Required]
    public long MovieId { get; set; }
}