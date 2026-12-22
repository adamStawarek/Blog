using Blog.Clients.Web.Api.Contracts;
using Blog.Domain.Entities;
using Blog.Tests.DatabaseUtils;
using Microsoft.EntityFrameworkCore;
using System.Net;

namespace Blog.Clients.Web.Api.Tests.Integration.Features.Images;

public class EditImageTests : TestBase
{
    public EditImageTests(BlogApplicationFactory factory) : base(factory)
    {
    }

    [Fact]
    public async Task Should_Return200OkAndUpdateImageInDatabase_When_EndpointIsCalled()
    {
        // Arrange
        BlogDbSeeder.Create(Context)
            .Add<Image>(x =>
            {
                x.Name = "Name";
                x.AltText = "Alt text";
            }, out var image);

        // Act
        var response = await Client.PutAsJsonAsync($"/api/images/{image.Id.Value}", new EditImageRequest
        {
            Name = "Name2",
            AltText = "Alt text2"
        });

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var updatedImage = await Context.Image
            .SingleOrDefaultAsync();

        Assert.Multiple(() =>
        {
            Assert.NotNull(updatedImage);
            Assert.Equal("Name2", updatedImage.Name);
            Assert.Equal("Alt text2", updatedImage.AltText);
            Assert.Equal(image.FileName, updatedImage.FileName);
        });
    }
}