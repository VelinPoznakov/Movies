using System.ComponentModel.DataAnnotations;
using Movie.Dto.Attributes;

using static Movie.Common.AppUser;

namespace Movie.Dto.Auth;

public class UpdateProfilePictureDto
{
    [Required]
    [ImageFile(ProfileImageMaxBytes)]
    public IFormFile ProfilePicture { get; set; } = null!;
} 