using System.ComponentModel.DataAnnotations;
using Movie.Dto.Attributes;

using static Movie.Common.AppUser;

namespace Movie.Dto.Auth
{
    public class RegisterDto
    {
        [Required]
        [StringLength(UsernameMaxLength, MinimumLength = UsernameMinLength)]
        [RegularExpression(UsernameRegex, ErrorMessage = "Username can contain only letters, digits and - . _ @ +")]
        public string Username { get; set; } = null!;

        [Required]
        [EmailAddress]
        [StringLength(EmailMaxLength)]
        public string Email { get; set; } = null!;

        [Required]
        [StringLength(PasswordMaxLength)]
        [PasswordRules]
        public string Password { get; set; } = null!;
    }
}