namespace Movie.Dto.Comments;

public class CommentDto
{
    public long Id { get; set; }
    
    public string CreatedAt { get; set; } = null!;
    
    public string Username { get; set; } = null!;
    
    public string Content { get; set; } = null!;

    public List<ReplyDto> ReplyDtos { get; set; }
        = new List<ReplyDto>();
    
    public long Likes { get; set; }
    
    public bool IsLiked { get; set; }

}