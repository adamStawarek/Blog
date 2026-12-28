using Blog.Application.Services.Email;
using Blog.Clients.Web.Api.Tests.Integration.Mocks;
using Blog.Domain.Entities;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.Data;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;

namespace Blog.Clients.Web.Api.Tests.Integration.Features.Account;

/// <summary>
/// Runs the application with real cookie authentication instead of the mocked one.
/// </summary>
public abstract class AccountTestBase : TestBase, IDisposable
{
    protected const string Password = "Test1234!";

    private readonly WebApplicationFactory<Program> _accountFactory;

    protected readonly HttpClient AccountClient;

    protected AccountTestBase(BlogApplicationFactory factory) : base(factory)
    {
        _accountFactory = factory
            .WithWebHostBuilder(x => x.UseSetting("AuthMock:Enabled", "false"));

        AccountClient = _accountFactory.CreateClient();
    }

    internal EmailSenderMock EmailSender =>
        (EmailSenderMock)_accountFactory.Services.GetRequiredService<IEmailSender>();

    protected override void InitializeCurrentUserData()
    {
        // Account tests create their own users
    }

    protected async Task<User> CreateUserAsync(string userName, string email, string password = Password, bool emailConfirmed = true)
    {
        // Uses the mocked-auth host, as auditing requires a current user and there is no HTTP request here
        var userManager = ServiceScope.ServiceProvider.GetRequiredService<UserManager<User>>();

        var user = new User
        {
            Id = Guid.NewGuid(),
            UserName = userName,
            Email = email,
            EmailConfirmed = emailConfirmed
        };

        var result = await userManager.CreateAsync(user, password);

        Assert.True(result.Succeeded, result.ToString());

        return user;
    }

    protected Task<HttpResponseMessage> LoginAsync(string login, string password = Password) =>
        AccountClient.PostAsJsonAsync("/account/login?useCookies=true", new LoginRequest
        {
            Email = login,
            Password = password
        });

    public void Dispose()
    {
        AccountClient.Dispose();
        _accountFactory.Dispose();

        GC.SuppressFinalize(this);
    }
}