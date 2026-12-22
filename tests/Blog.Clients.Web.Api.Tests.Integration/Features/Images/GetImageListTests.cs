using Blog.Clients.Web.Api.Contracts;
using Blog.Domain.Entities;
using Blog.Tests.DatabaseUtils;
using System.Net;

namespace Blog.Clients.Web.Api.Tests.Integration.Features.Images;

public class GetImageListTests : TestBase
{
    public GetImageListTests(BlogApplicationFactory factory) : base(factory)
    {
    }

    [Fact]
    public async Task Should_ReturnImageList_When_EndpointIsCalled()
    {
        // Arrange
        BlogDbSeeder.Create(Context)
            .Add<Image>(x =>
            {
                x.Name = "A";
                x.FileName = "a.png";
                x.AltText = "Alt A";
                x.Bytes = 100;
            }, out _)
            .Add<Image>(x =>
            {
                x.Name = "B";
                x.FileName = "b.png";
                x.AltText = "Alt B";
                x.Bytes = 200;
            }, out _)
            .Add<Image>(x =>
            {
                x.Name = "C";
                x.FileName = "c.png";
                x.AltText = "Alt C";
                x.Bytes = 300;
            }, out _);

        // Act
        var response = await Client.GetAsync("/api/images?page=0&itemsPerPage=5");

        // Assert
        var responseBody = await response.Content.ReadAsStringAsync();

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        await VerifyJson(responseBody);
    }

    [Fact]
    public async Task Should_ReturnMatchingImages_When_NameIsProvided()
    {
        // Arrange
        BlogDbSeeder.Create(Context)
            .Add<Image>(x =>
            {
                x.Name = "system-diagram";
            }, out var image)
            .Add<Image>(x =>
            {
                x.Name = "photo";
            }, out _);

        // Act
        var response = await Client.GetAsync("/api/images?page=0&itemsPerPage=5&name=diagram");

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var images = await response.Content.ReadFromJsonAsync<GetImageListResponse>();

        Assert.Equal(1, images!.TotalItems);
        Assert.Equal(image.Id.Value, Assert.Single(images.Items).Id);
    }
}