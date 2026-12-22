using System.Buffers.Text;
using System.Net;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;
using Movie.Dto.Token;
using Movie.Data.Entities;
using Movie.Common.Exceptions;
using Movie.Data.Repositories.Interfaces;
using Movie.Services.Interfaces;
using JwtRegisteredClaimNames = System.IdentityModel.Tokens.Jwt.JwtRegisteredClaimNames;

namespace Movie.Services;

public class TokenService: ITokenService
{
    private readonly IConfigurationSection _jwtSection;
    private readonly UserManager<AppUser> _userManager;
    private readonly IBaseRepository<RefreshToken> _refreshTokenRepository;
    
    public TokenService(
        IConfiguration configuration,
        UserManager<AppUser> userManager,
        IBaseRepository<RefreshToken> refreshTokenRepository)
    {
        _jwtSection = configuration.GetSection("Jwt");
        _userManager = userManager;
        _refreshTokenRepository = refreshTokenRepository;
    }
    
    public async Task<TokenDto> CreateAccessTokenAsync(AppUser user)
    {
        IList<string> userRoles = await _userManager
            .GetRolesAsync(user);

        List<Claim> claims = new List<Claim>()
        {
            new Claim(JwtRegisteredClaimNames.Sub, user.Id.ToString()),
            new Claim(JwtRegisteredClaimNames.UniqueName, user.UserName!),
            new Claim(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString())
        };
        
        claims.AddRange(userRoles.Select(r => new Claim("role", r)));

        SymmetricSecurityKey key = new SymmetricSecurityKey(
            Encoding.UTF8.GetBytes(_jwtSection["SigningKey"]!));
        
        int minutes = _jwtSection.GetValue<int>("AccessTokenMinutes");
        DateTime issued = DateTime.UtcNow;
        DateTime expireDate = DateTime.UtcNow.AddMinutes(minutes);

        SecurityTokenDescriptor descriptor = new SecurityTokenDescriptor()
        {
            Subject = new ClaimsIdentity(claims),
            Issuer = _jwtSection["Issuer"],
            Audience = _jwtSection["Audience"],
            IssuedAt = issued,
            NotBefore = issued,
            Expires = expireDate,
            SigningCredentials = new SigningCredentials(key, SecurityAlgorithms.HmacSha256)
        };

        return new TokenDto()
        {
            Token = new JsonWebTokenHandler().CreateToken(descriptor),
            ExpiresIn = minutes * 60
        };
    }

    public async Task<RefreshTokenDto> CreateRefreshTokenAsync(Guid userId, IPAddress? ip)
    {
        string token = Base64Url.EncodeToString(RandomNumberGenerator.GetBytes(64));
        DateTime now = DateTime.UtcNow;

        RefreshToken refreshToken = new RefreshToken()
        {
            UserId = userId,
            TokenHash = HashToken(token),
            FamilyId = Guid.NewGuid(),
            CreatedAt = now,
            ExpiresAt = now.AddHours(_jwtSection.GetValue<int>("RefreshTokenHours")),
            AbsoluteExpiresAt = now.AddDays(_jwtSection.GetValue<int>("RefreshTokenAbsoluteDays")),
            CreatedByIp = ip?.ToString()
        };

        bool result = await _refreshTokenRepository
            .CreateEntityAsync(refreshToken);

        if (!result)
            throw new DataPersistFail("Refresh token was not saved!");

        return new RefreshTokenDto()
        {
            Token = token,
            ExpiresIn = (int)(refreshToken.ExpiresAt - now).TotalSeconds
        };
    }

    public async Task<(TokenDto AccessToken, RefreshTokenDto RefreshToken)?> RefreshAsync(string token, string? ip)
    {
        string hash = HashToken(token);
        DateTime now = DateTime.UtcNow;

        RefreshToken? oldToken = (await _refreshTokenRepository
            .GetAllAsync<RefreshToken>(
                filter: t => t.TokenHash == hash,
                include: t => t.Include(r => r.User)))
            .FirstOrDefault();

        if (oldToken == null || oldToken.ExpiresAt <= now)
            return null;

        if (oldToken.RevokedAt != null)
        {
            int graceSeconds = _jwtSection.GetValue<int>("RefreshTokenGraceSeconds");

            if (oldToken.ReplacedByTokenId == null || oldToken.RevokedAt.Value.AddSeconds(graceSeconds) < now)
            {
                await CancelTokenAsync(token);
                return null;
            }
        }

        string newToken = Base64Url.EncodeToString(RandomNumberGenerator.GetBytes(64));
        DateTime expiresAt = now.AddHours(_jwtSection.GetValue<int>("RefreshTokenHours"));

        RefreshToken newRefreshToken = new RefreshToken()
        {
            UserId = oldToken.UserId,
            TokenHash = HashToken(newToken),
            FamilyId = oldToken.FamilyId,
            CreatedAt = now,
            ExpiresAt = expiresAt < oldToken.AbsoluteExpiresAt ? expiresAt : oldToken.AbsoluteExpiresAt,
            AbsoluteExpiresAt = oldToken.AbsoluteExpiresAt,
            CreatedByIp = ip
        };

        bool result = await _refreshTokenRepository
            .CreateEntityAsync(newRefreshToken);

        if (!result)
            throw new DataPersistFail("Refresh token was not saved!");

        await _refreshTokenRepository.UpdateEntityPropertyAsync(
            filter: t => t.Id == oldToken.Id && t.RevokedAt == null,
            setters: s => s
                .SetProperty(t => t.RevokedAt, now)
                .SetProperty(t => t.ReplacedByTokenId, newRefreshToken.Id));

        TokenDto accessToken = await CreateAccessTokenAsync(oldToken.User);

        return (accessToken, new RefreshTokenDto()
        {
            Token = newToken,
            ExpiresIn = (int)(newRefreshToken.ExpiresAt - now).TotalSeconds
        });
    }

    public async Task CancelTokenAsync(string token)
    {
        string hash = HashToken(token);
        DateTime now = DateTime.UtcNow;

        RefreshToken? refreshToken = (await _refreshTokenRepository
            .GetAllAsync<RefreshToken>(filter: t => t.TokenHash == hash))
            .FirstOrDefault();

        if (refreshToken == null)
            return;
        
        await _refreshTokenRepository.UpdateEntityPropertyAsync(
            filter: t => t.FamilyId == refreshToken.FamilyId,
            setters: s => s
                .SetProperty(t => t.RevokedAt, now)
                .SetProperty(t => t.ReplacedByTokenId, (Guid?)null));
    }

    public async Task CancelAllTokensAsync(Guid userId)
    {
        DateTime now = DateTime.UtcNow;

        await _refreshTokenRepository.UpdateEntityPropertyAsync(
            filter: t => t.UserId == userId,
            setters: s => s
                .SetProperty(t => t.RevokedAt, now)
                .SetProperty(t => t.ReplacedByTokenId, (Guid?)null));
    }

    private string HashToken(string token)
    {
        byte[] hash = SHA256.HashData(Encoding.UTF8.GetBytes(token));
        return Convert.ToHexString(hash);
    }
}