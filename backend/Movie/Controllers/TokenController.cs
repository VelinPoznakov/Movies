using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Movie.Dtos.Attributes;
using Movie.Dtos.Token;
using Movie.Services.Interfaces;

using static Movie.Common.ApplicationConstans;

namespace Movie.Controllers;

[ApiController]
[Route("api/[controller]")]
[SkipTracking]
public class TokenController: ControllerBase
{
    private readonly ITokenService _tokenService;
    private readonly ILogger<TokenController> _logger;
    
    public TokenController(ITokenService tokenService, ILogger<TokenController> logger)
    {
        _tokenService = tokenService;
        _logger = logger;
    }
    
    [HttpPost]
    [Route("refresh")]
    public async Task<ActionResult> RefreshToken()
    {
        try
        {
            string? refreshToken = Request.Cookies["refreshToken"];
        
            if (string.IsNullOrEmpty(refreshToken))
                return Unauthorized();
        
            (TokenDto AccessToken, RefreshTokenDto RefreshToken)? tokens = await _tokenService
                .RefreshAsync(refreshToken, HttpContext.Connection.RemoteIpAddress?.ToString());

            if (tokens == null)
            {
                Response.Cookies.Delete("refreshToken", new CookieOptions { Path = "/api" });
                return Unauthorized();
            }
        
            Response.Cookies.Append(
                "refreshToken",
                tokens.Value.RefreshToken.Token,
                new CookieOptions
                {
                    HttpOnly = true,
                    Secure = Request.IsHttps,
                    SameSite = SameSiteMode.Strict,
                    MaxAge = TimeSpan.FromSeconds(tokens.Value.RefreshToken.ExpiresIn),
                    Path = "/api"
                }
            );
        
            return Ok(tokens.Value.AccessToken);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, DefaultServerErrorMessage);
            return StatusCode(500, DefaultServerErrorMessage);
        }
    }
}