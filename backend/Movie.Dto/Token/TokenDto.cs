namespace Movie.Dto.Token
{
    public class TokenDto
    {
        public string Token { get; set; } = null!;
        
        public int ExpiresIn { get; set; }
    }
}
