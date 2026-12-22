using Movie.Dto.Auth;
using Movie.Data.Entities;

namespace Movie.Services.Interfaces;

public interface IAuthService
{
    Task<AppUser> LoginUserAsync(LoginUserDto loginUserDto);
    Task<AppUser> RegisterUserAsync(RegisterDto registerDto);
    Task<string> UpdateProfilePictureAsync(string userId, IFormFile profilePicture);
    Task<ProfileDataDto> GetProfileDataAsync(Guid userId);
}