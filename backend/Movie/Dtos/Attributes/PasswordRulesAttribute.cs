using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Options;

namespace Movie.Common.Validation;

public class PasswordRulesAttribute: ValidationAttribute
{
    protected override ValidationResult? IsValid(object? value, ValidationContext validationContext)
    {
        if (value is not string password)
            return ValidationResult.Success;

        PasswordOptions rules = validationContext
            .GetRequiredService<IOptions<IdentityOptions>>().Value.Password;

        List<string> errors = new List<string>();

        if (password.Length < rules.RequiredLength)
            errors.Add($"at least {rules.RequiredLength} characters");

        if (rules.RequireDigit && !password.Any(c => c >= '0' && c <= '9'))
            errors.Add("a digit");

        if (rules.RequireLowercase && !password.Any(c => c >= 'a' && c <= 'z'))
            errors.Add("a lowercase letter");

        if (rules.RequireUppercase && !password.Any(c => c >= 'A' && c <= 'Z'))
            errors.Add("an uppercase letter");

        if (rules.RequireNonAlphanumeric && password.All(char.IsLetterOrDigit))
            errors.Add("a symbol");

        if (errors.Count == 0)
            return ValidationResult.Success;

        return new ValidationResult(
            $"Password must contain {string.Join(", ", errors)}.",
            new[] { validationContext.MemberName! });
    }
}