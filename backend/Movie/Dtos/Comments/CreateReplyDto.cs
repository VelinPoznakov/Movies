namespace Movie.Dtos.Comments;

public class CreateReplyDto: CreateCommentDto
{
    public long ParentCommentId { get; set; }
}