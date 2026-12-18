namespace Movie.Dtos.Comments;

public class CommentsCollectionDto
{
    public List<CommentDto> Comments { get; set; } 
        = new List<CommentDto>();
    
    public int Page { get; set; }
    
    public int TotalPages { get; set; }
}