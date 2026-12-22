using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Movie.Dto.Auth;
using Movie.Dto.Token;
using Movie.Data.Entities;
using Movie.Common.Exceptions;
using Movie.Dto.Attributes;
using Movie.Services.Interfaces;

using static Movie.Common.ApplicationConstans;

namespace Movie.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    [SkipTracking]
    public class AccountController: ControllerBase
    {
        private readonly ITokenService _tokenService;
        private readonly ILogger<AccountController> _logger;
        private readonly IAuthService _authService;

        public AccountController(
            ITokenService tokenService,
            ILogger<AccountController> logger,
            IAuthService authService)
        {
            _tokenService = tokenService;
            _logger = logger;
            _authService = authService;
        }

        [HttpPost("login")]
        public async Task<ActionResult> Login(LoginUserDto request)
        {
            try
            {
                AppUser user = await _authService.LoginUserAsync(request);

                TokenDto accessToken = await _tokenService
                    .CreateAccessTokenAsync(user);
                
                RefreshTokenDto refreshToken = await _tokenService
                    .CreateRefreshTokenAsync(user.Id, HttpContext.Connection.RemoteIpAddress);
                
                Response.Cookies.Append(
                    "refreshToken",
                    refreshToken.Token,
                    new CookieOptions
                    {
                        HttpOnly = true,
                        Secure = Request.IsHttps,
                        SameSite = SameSiteMode.Strict,
                        MaxAge = TimeSpan.FromSeconds(refreshToken.ExpiresIn),
                        Path = "/api"
                    }
                );

                return Ok(accessToken);
            }
            catch(AuthenticationProblem ex)
            {
                return Unauthorized(ex.Message);
            }
            catch(LockoutException ex)
            {
                return StatusCode(StatusCodes.Status423Locked, ex.Message);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, DefaultServerErrorMessage);
                return StatusCode(500, DefaultServerErrorMessage);
            }
        }

        [HttpPost("register")]
        public async Task<ActionResult> Register(RegisterDto request)
        {
            try
            {
                AppUser user = await _authService.RegisterUserAsync(request);

                TokenDto accessToken = await _tokenService
                    .CreateAccessTokenAsync(user);

                RefreshTokenDto refreshToken = await _tokenService
                    .CreateRefreshTokenAsync(user.Id, HttpContext.Connection.RemoteIpAddress);

                Response.Cookies.Append(
                    "refreshToken",
                    refreshToken.Token,
                    new CookieOptions
                    {
                        HttpOnly = true,
                        Secure = Request.IsHttps,
                        SameSite = SameSiteMode.Strict,
                        MaxAge = TimeSpan.FromSeconds(refreshToken.ExpiresIn),
                        Path = "/api"
                    }
                );

                return Ok(accessToken);
            }
            catch (AuthenticationProblem ex)
            {
                ModelState.AddModelError(string.Empty, ex.Message);
                return ValidationProblem(ModelState);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, DefaultServerErrorMessage);
                return StatusCode(500, DefaultServerErrorMessage);
            }
        }

        [HttpPost("logout")]
        public async Task<ActionResult> Logout()
        {
            try
            {
                string? refreshToken = Request.Cookies["refreshToken"];

                if (!string.IsNullOrEmpty(refreshToken))
                    await _tokenService.CancelTokenAsync(refreshToken);

                Response.Cookies.Delete("refreshToken", new CookieOptions { Path = "/api" });

                return Ok();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, DefaultServerErrorMessage);
                return StatusCode(500, DefaultServerErrorMessage);
            }
        }
        
        [HttpPost("logout-all")]
        public async Task<ActionResult> LogoutAll()
        {
            try
            {
                if (!Guid.TryParse(User.FindFirstValue("sub"), out Guid userId))
                    return Unauthorized();

                await _tokenService.CancelAllTokensAsync(userId);

                Response.Cookies.Delete("refreshToken", new CookieOptions { Path = "/api" });

                return Ok();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, DefaultServerErrorMessage);
                return StatusCode(500, DefaultServerErrorMessage);
            }
        }

        [Authorize]
        [HttpPut("profile-picture")]
        [RequestSizeLimit(3 * 1024 * 1024)]
        public async Task<ActionResult> UpdateProfilePicture(UpdateProfilePictureDto request)
        {
            try
            {
                string userId = User.FindFirstValue("sub")!;
                string newUrl = await _authService.UpdateProfilePictureAsync(userId, request.ProfilePicture);

                return Ok(new
                {
                    PictureUrl = newUrl
                });
            }
            catch (AuthenticationProblem)
            {
                return Unauthorized();
            }
            catch (DataPersistFail ex)
            {
                _logger.LogError(ex, ex.Message);
                return StatusCode(500, DefaultServerErrorMessage);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, DefaultServerErrorMessage);
                return StatusCode(500, DefaultServerErrorMessage);
            }
        }

        [Authorize]
        [HttpGet("profile")]
        public async Task<ActionResult<ProfileDataDto>> GetProfile()
        {
            try
            {
                if(!Guid.TryParse(User.FindFirstValue("sub"), out Guid userId))
                    return Unauthorized();
                
                ProfileDataDto profileData = await _authService.GetProfileDataAsync(userId);

                return Ok(profileData);
            }
            catch(EntityNotFoundException)
            {
                return NotFound();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, DefaultServerErrorMessage);
                return StatusCode(500, DefaultServerErrorMessage);
            }
        }
    }
}
