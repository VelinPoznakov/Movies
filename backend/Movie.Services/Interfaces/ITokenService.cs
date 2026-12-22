using System.Net;
using Movie.Dto.Token;
using Movie.Data.Entities;

namespace Movie.Services.Interfaces;

public interface ITokenService
{
    Task<TokenDto> CreateAccessTokenAsync(AppUser user);

    Task<RefreshTokenDto> CreateRefreshTokenAsync(Guid userId, IPAddress? ip);

    Task<(TokenDto AccessToken, RefreshTokenDto RefreshToken)?> RefreshAsync(string token, string? ip);

    Task CancelTokenAsync(string token);

    Task CancelAllTokensAsync(Guid userId);
}
