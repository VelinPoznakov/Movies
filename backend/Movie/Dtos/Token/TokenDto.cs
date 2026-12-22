namespace Movie.Dtos.Token
{
    public class TokenDto
    {
        public string Token { get; set; } = null!;
        
        public int ExpiresIn { get; set; }
    }
}
