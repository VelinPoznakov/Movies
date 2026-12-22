using System.ComponentModel.DataAnnotations;
using Movie.Dtos.Attributes;

using static Movie.Common.EntitiesConstants.AppUser;

namespace Movie.Dtos.Auth;

public class UpdateProfilePictureDto
{
    [Required]
    [ImageFile(ProfileImageUrlMaxLength)]
    public IFormFile ProfilePicture { get; set; } = null!;
} 