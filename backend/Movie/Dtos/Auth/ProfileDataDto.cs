namespace Movie.Dtos.Auth;

public class ProfileDataDto
{
    public string Username { get; set; } = null!;
    
    public string Email { get; set; } = null!;
    
    public string? UserImageBlobUrl { get; set; }
    
    public string CreatedAt { get; set; } = null!;
}