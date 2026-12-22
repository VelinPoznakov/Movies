namespace Movie.Dto.Comments;

public class CreateReplyDto: CreateCommentDto
{
    public long ParentCommentId { get; set; }
}