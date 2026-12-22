namespace Movie.Dtos.Comments;

public class ReplyDto: CommentDto
{
    public long? ParentCommentId { get; set; }
}