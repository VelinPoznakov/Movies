using System.Globalization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.StaticFiles;
using Movie.Dto.Auth;
using Movie.Data.Entities;
using Movie.Data.Entities.Enums;
using Movie.Common.Exceptions;
using Movie.Infrastructure.ExternalSystems.Contracts;
using Movie.Data.Repositories.Interfaces;
using Movie.Services.Interfaces;

namespace Movie.Services;

public class AuthService: IAuthService
{
    private readonly UserManager<AppUser> _userManager;
    private readonly SignInManager<AppUser> _signInManager;
    private readonly IBlobHandler _blobHandler;
    private readonly IConfigurationSection _blobContainersSection;
    private readonly IBaseRepository<AppUser> _userRepository;
    
    public AuthService(
        UserManager<AppUser> userManager,
        SignInManager<AppUser> signInManager,
        IBlobHandler blobHandler,
        IConfiguration config,
        IBaseRepository<AppUser> userRepository)
    {
        _userManager = userManager;
        _signInManager = signInManager;
        _blobHandler = blobHandler;
        _blobContainersSection = config.GetSection("BlobStorage:Containers");
        _userRepository = userRepository;
    }
    
    public async Task<AppUser> LoginUserAsync(LoginUserDto loginUserDto)
    {
        AppUser? appUser = await _userManager
            .FindByEmailAsync(loginUserDto.Email);
        
        if(appUser == null)
            throw new AuthenticationProblem("Invalid email or password");
        
        bool canSignIn = await _signInManager
            .CanSignInAsync(appUser);
        
        if(!canSignIn)
            throw new AuthenticationProblem("User cannot sign in");
        
        SignInResult loginResult = await _signInManager
            .CheckPasswordSignInAsync(appUser, loginUserDto.Password, true);
        
        if(loginResult.IsLockedOut)
            throw new LockoutException("User account is locked out");
        
        if(!loginResult.Succeeded)
            throw new AuthenticationProblem("Invalid email or password");
        
        appUser.LastLogInAt = DateTime.UtcNow;
        await _userManager.UpdateAsync(appUser);
        
        return appUser;
    }

    public async Task<AppUser> RegisterUserAsync(RegisterDto registerDto)
    {
        AppUser? usernameExists = await _userManager
            .FindByNameAsync(registerDto.Username);
        
        if(usernameExists != null)
            throw new AuthenticationProblem("Username already exists");
        
        AppUser? emailExists = await _userManager
            .FindByEmailAsync(registerDto.Email);
        
        if(emailExists != null)
            throw new AuthenticationProblem("Email already exists");

        AppUser newUser = new AppUser()
        {
            Email = registerDto.Email,
            UserName = registerDto.Username,
            LastLogInAt = DateTime.UtcNow
        };
        
        IdentityResult userCreationResult = await _userManager
            .CreateAsync(newUser, registerDto.Password);
        
        if(!userCreationResult.Succeeded)
            throw new AuthenticationProblem("User registration failed");
        
        IdentityResult userRoleResult = await _userManager
            .AddToRoleAsync(newUser, nameof(UserRole.User));
        
        if(!userRoleResult.Succeeded)
            throw new AuthenticationProblem("User role assignment failed");

        return newUser;
    }

    public async Task<string> UpdateProfilePictureAsync(string userId, IFormFile profilePicture)
    {
        AppUser? user = await _userManager.FindByIdAsync(userId);

        if (user == null)
            throw new AuthenticationProblem("User not found");

        string blobContainerName = _blobContainersSection
            .GetValue<string>("UserProfile")!;

        string blobName = $"{Guid.NewGuid()}" +
                          $"{Path.GetExtension(profilePicture.FileName).ToLowerInvariant()}";

        new FileExtensionContentTypeProvider().TryGetContentType(blobName,
            out string? contentType);

        string newUrl;
        await using (Stream stream = profilePicture.OpenReadStream())
            newUrl = await _blobHandler.UploadAsync(blobContainerName, blobName, stream, contentType!);

        string? oldUrl = user.UserImageBlobUrl;
        user.UserImageBlobUrl = newUrl;
        user.LastUpdatedAt = DateTime.UtcNow;

        IdentityResult userUpdateResult = await _userManager.UpdateAsync(user);

        if (!userUpdateResult.Succeeded)
        {
            await _blobHandler.DeleteAsync(newUrl, blobContainerName);
            throw new DataPersistFail("Cannot update user data");
        }

        if (oldUrl != null)
            await _blobHandler.DeleteAsync(oldUrl, blobContainerName);

        return newUrl;
    }

    public async Task<ProfileDataDto> GetProfileDataAsync(Guid userId)
    {
        ProfileDataDto? userDto = await _userRepository
            .GetEntityByIdAsync<Guid, ProfileDataDto>(
                id: userId,
                projection: u => new ProfileDataDto()
                {
                    Username = u.UserName!,
                    Email = u.Email!,
                    CreatedAt = u.CreatedAt.ToString("dd-MM-yyyy HH:mm:ss", CultureInfo.InvariantCulture),
                    UserImageBlobUrl = u.UserImageBlobUrl
                },
                asSplitQuery: false
            );

        if (userDto == null)
            throw new EntityNotFoundException("User was not found");
        
        return userDto;
    }
}