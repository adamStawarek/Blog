using Blog.Clients.Web.Api.Contracts;
using System.Net;

namespace Blog.Clients.Web.Api.Tests.Integration.Features.Account;

public class LoginTests : AccountTestBase
{
    private const string UserName = "john";
    private const string Email = "john@example.com";

    public LoginTests(BlogApplicationFactory factory) : base(factory)
    {
    }

    [Theory]
    [InlineData(UserName)]
    [InlineData(Email)]
    [InlineData("John@Example.COM")]
    public async Task Should_SignInUser_When_UserNameOrEmailIsProvided(string login)
    {
        // Arrange
        var user = await CreateUserAsync(UserName, Email);

        // Act
        var response = await LoginAsync(login);

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        await AssertSignedInAsAsync(user.Id);
    }

    [Theory]
    [InlineData(UserName)]
    [InlineData(Email)]
    public async Task Should_Return401Unauthorized_When_PasswordIsInvalid(string login)
    {
        // Arrange
        await CreateUserAsync(UserName, Email);

        // Act
        var response = await LoginAsync(login, "Invalid1234!");

        // Assert
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Theory]
    [InlineData("unknown")]
    [InlineData("unknown@example.com")]
    public async Task Should_Return401Unauthorized_When_UserDoesNotExist(string login)
    {
        // Arrange
        await CreateUserAsync(UserName, Email);

        // Act
        var response = await LoginAsync(login);

        // Assert
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Theory]
    [InlineData(UserName)]
    [InlineData(Email)]
    public async Task Should_Return401Unauthorized_When_EmailIsNotConfirmed(string login)
    {
        // Arrange
        await CreateUserAsync(UserName, Email, emailConfirmed: false);

        // Act
        var response = await LoginAsync(login);

        // Assert
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Should_SignInEmailOwner_When_EmailIsUsedAsUserNameByAnotherUser()
    {
        // Arrange
        await CreateUserAsync(userName: Email, email: "other@example.com", password: "Other1234!");
        var emailOwner = await CreateUserAsync(UserName, Email);

        // Act
        var response = await LoginAsync(Email);

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        await AssertSignedInAsAsync(emailOwner.Id);
    }

    private async Task AssertSignedInAsAsync(Guid userId)
    {
        var accountInfo = await AccountClient.GetFromJsonAsync<GetAccountInfoResponse>("/account/info");

        Assert.Equal(userId, accountInfo!.Id);
    }
}