using Blog.Domain.Entities;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Options;

namespace Blog.Clients.Web.Api.Auth;

/// <summary>
/// Allows signing in with either email or user name.
/// </summary>
public sealed class BlogSignInManager : SignInManager<User>
{
    public BlogSignInManager(
        UserManager<User> userManager,
        IHttpContextAccessor contextAccessor,
        IUserClaimsPrincipalFactory<User> claimsFactory,
        IOptions<IdentityOptions> optionsAccessor,
        ILogger<SignInManager<User>> logger,
        IAuthenticationSchemeProvider schemes,
        IUserConfirmation<User> confirmation)
        : base(userManager, contextAccessor, claimsFactory, optionsAccessor, logger, schemes, confirmation)
    {
    }

    public override async Task<SignInResult> PasswordSignInAsync(string userName, string password, bool isPersistent, bool lockoutOnFailure)
    {
        // Email takes precedence, otherwise registering someone else's email as a user name would block their login
        var user = await UserManager.FindByEmailAsync(userName);

        return user is null
            ? await base.PasswordSignInAsync(userName, password, isPersistent, lockoutOnFailure)
            : await PasswordSignInAsync(user, password, isPersistent, lockoutOnFailure);
    }
}