using System.ComponentModel.DataAnnotations;

using static Movie.Common.Comment;

namespace Movie.Dto.Comments;

public class CreateCommentDto
{
    [Required]
    [StringLength(ContentMaxLength, MinimumLength = ContentMinLength)]
    public string Content { get; set; } = null!;
    
    [Required]
    public long MovieId { get; set; }
}