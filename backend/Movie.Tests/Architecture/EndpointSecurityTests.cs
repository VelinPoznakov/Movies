using System.Reflection;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Routing;
using Movie.Dto.Attributes;

namespace Movie.Tests.Architecture;

/// <summary>Rules every endpoint must follow, including the ones added later.</summary>
public class EndpointSecurityTests
{
    // These change data but must work without an access token.
    private static readonly string[] PublicWrites =
    [
        "AccountController.Login",
        "AccountController.Register",
        "AccountController.Logout",
        "AccountController.LogoutAll", // checks the user itself and returns 401
        "TokenController.RefreshToken"
    ];

    private static readonly IReadOnlyList<MethodInfo> Actions = typeof(Program).Assembly.GetTypes()
        .Where(type => type.IsAssignableTo(typeof(ControllerBase)) && !type.IsAbstract)
        .SelectMany(type => type.GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly))
        .Where(method => method.GetCustomAttributes<HttpMethodAttribute>().Any())
        .ToList();

    [Fact]
    public void Endpoints_that_change_data_require_a_signed_in_user()
    {
        IEnumerable<string> open = Actions
            .Where(action => action.GetCustomAttributes<HttpMethodAttribute>()
                .Any(http => http.HttpMethods.Any(method => method != "GET")))
            .Where(action => !Has<AuthorizeAttribute>(action) || Has<AllowAnonymousAttribute>(action))
            .Select(Name)
            .Except(PublicWrites);

        Assert.Empty(open);
    }

    [Theory]
    [InlineData("AccountController")]
    [InlineData("TokenController")]
    public void Controllers_with_passwords_or_tokens_are_not_tracked(string controller)
    {
        List<MethodInfo> actions = Actions.Where(action => action.DeclaringType!.Name == controller).ToList();

        Assert.NotEmpty(actions);
        Assert.All(actions, action => Assert.True(Has<SkipTrackingAttribute>(action), Name(action)));
    }

    private static bool Has<TAttribute>(MethodInfo action) where TAttribute : Attribute
        => action.GetCustomAttribute<TAttribute>() != null
           || action.DeclaringType!.GetCustomAttribute<TAttribute>() != null;

    private static string Name(MethodInfo action) => $"{action.DeclaringType!.Name}.{action.Name}";
}
