using Blog.Clients.Web.Api.Contracts;
using Microsoft.EntityFrameworkCore;
using System.Net;

namespace Blog.Clients.Web.Api.Tests.Integration.Features.Account;

public class CreateAccountTests : AccountTestBase
{
    private const string UserName = "john";
    private const string Email = "john@example.com";

    public CreateAccountTests(BlogApplicationFactory factory) : base(factory)
    {
    }

    [Fact]
    public async Task Should_CreateUnconfirmedUserAndSendConfirmationEmail_When_RequestIsValid()
    {
        // Act
        var response = await SignUpAsync(UserName, Email);

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var user = await Context.User.SingleAsync();
        var email = Assert.Single(EmailSender.SentEmails);

        Assert.Multiple(() =>
        {
            Assert.Equal(UserName, user.UserName);
            Assert.Equal(Email, user.Email);
            Assert.False(user.EmailConfirmed);
            Assert.Equal(Email, email.Receiver);
            Assert.Contains(user.Id.ToString(), email.Message);
        });
    }

    [Theory]
    [InlineData("other", Email, Password)]
    [InlineData(UserName, "other@example.com", Password)]
    [InlineData("other", "other@example.com", "weak")]
    public async Task Should_Return400BadRequestAndNotCreateUser_When_RequestIsInvalid(string userName, string email, string password)
    {
        // Arrange
        var existingUser = await CreateUserAsync(UserName, Email);

        // Act
        var response = await SignUpAsync(userName, email, password);

        // Assert
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);

        var user = await Context.User.SingleAsync();

        Assert.Equal(existingUser.Id, user.Id);
        Assert.Empty(EmailSender.SentEmails);
    }

    [Fact]
    public async Task Should_AllowLoginWithEmail_When_AccountIsConfirmed()
    {
        // Arrange
        await SignUpAsync(UserName, Email);

        var message = Assert.Single(EmailSender.SentEmails).Message;
        var confirmationLink = new Uri(message[message.IndexOf("https://", StringComparison.Ordinal)..]);

        // Act
        var confirmResponse = await AccountClient.GetAsync(confirmationLink.PathAndQuery);
        var loginResponse = await LoginAsync(Email);

        // Assert
        Assert.Equal(HttpStatusCode.OK, confirmResponse.StatusCode);
        Assert.Equal(HttpStatusCode.OK, loginResponse.StatusCode);
    }

    private Task<HttpResponseMessage> SignUpAsync(string userName, string email, string password = Password) =>
        AccountClient.PostAsJsonAsync("/account", new CreateAccountRequest
        {
            UserName = userName,
            Email = email,
            Password = password
        });
}