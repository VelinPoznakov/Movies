namespace Movie.Dtos.Comments;

public class SingleCommentDto
{
    public long CommentId { get; set; }
    
    public string Content { get; set; } = null!;
}