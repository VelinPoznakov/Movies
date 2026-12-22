namespace Movie.Dto.Comments;

public class ReplyDto: CommentDto
{
    public long? ParentCommentId { get; set; }
}