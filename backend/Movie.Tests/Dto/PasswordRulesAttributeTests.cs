using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Identity;
using Movie.Dto.Attributes;

namespace Movie.Tests.Dto;

public class PasswordRulesAttributeTests
{
    [Fact]
    public void Accepts_a_password_that_follows_every_rule() => Assert.Null(Validate("Str0ng!Password"));

    [Theory]
    [InlineData("Sh0rt!", "at least 12 characters")]
    [InlineData("NoDigits!Password", "a digit")]
    [InlineData("N0LOWERCASE!HERE", "a lowercase letter")]
    [InlineData("n0uppercase!here", "an uppercase letter")]
    [InlineData("N0SymbolsInHere", "a symbol")]
    public void Names_the_rule_that_is_broken(string password, string rule)
        => Assert.Equal($"Password must contain {rule}.", Validate(password));

    [Fact]
    public void Lists_every_broken_rule_at_once()
        => Assert.Equal(
            "Password must contain at least 12 characters, a digit, an uppercase letter, a symbol.",
            Validate("abc"));

    [Fact]
    public void Follows_the_configured_rules()
        => Assert.Null(Validate("abcd", new PasswordOptions
        {
            RequiredLength = 4,
            RequireDigit = false,
            RequireUppercase = false,
            RequireNonAlphanumeric = false
        }));

    private static string? Validate(string password, PasswordOptions? rules = null)
    {
        ServiceProvider services = new ServiceCollection()
            .AddOptions()
            .Configure<IdentityOptions>(options => options.Password = rules ?? new PasswordOptions { RequiredLength = 12 })
            .BuildServiceProvider();

        return new PasswordRulesAttribute()
            .GetValidationResult(password, new ValidationContext(new object(), services, null) { MemberName = "Password" })
            ?.ErrorMessage;
    }
}
