using Blog.Application.Options;
using Blog.Domain.Entities;
using Blog.Tests.DatabaseUtils;
using Microsoft.AspNetCore.Hosting;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using System.Net;

namespace Blog.Clients.Web.Api.Tests.Integration.Features.Images;

public class DeleteImageTests : TestBase
{
    public DeleteImageTests(BlogApplicationFactory factory) : base(factory)
    {
    }

    [Fact]
    public async Task Should_Return200OkAndDeleteImage_When_EndpointIsCalled()
    {
        // Arrange
        var environment = ServiceScope.ServiceProvider.GetRequiredService<IWebHostEnvironment>();
        var options = ServiceScope.ServiceProvider.GetRequiredService<IOptions<BlogGeneralOptions>>();

        BlogDbSeeder.Create(Context)
            .Add<Image>(_ => { }, out var image);

        var path = Path.Combine(environment.ContentRootPath, options.Value.ImagesDirectory, image.FileName);

        await File.WriteAllBytesAsync(path, [1, 2, 3]);

        try
        {
            // Act
            var response = await Client.DeleteAsync($"/api/images/{image.Id.Value}");

            // Assert
            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
            Assert.False(File.Exists(path));

            var deletedImage = await Context.Image
                .IgnoreQueryFilters()
                .SingleOrDefaultAsync();

            Assert.Multiple(() =>
            {
                Assert.NotNull(deletedImage);
                Assert.False(deletedImage.Meta_IsActive);
            });
        }
        finally
        {
            File.Delete(path);
        }
    }

    [Fact]
    public async Task Should_Return400BadRequestAndKeepImage_When_ImageIsUsedInArticle()
    {
        // Arrange
        BlogDbSeeder.Create(Context)
            .Add<Image>(_ => { }, out var image)
            .Add<Article>(x =>
            {
                x.Title = "Title";
                x.Content = $"<img src=\"/media/{image.FileName}\">";
                x.AuthorId = UserId;
            }, out _);

        // Act
        var response = await Client.DeleteAsync($"/api/images/{image.Id.Value}");

        // Assert
        var responseBody = await response.Content.ReadAsStringAsync();

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Contains("Title", responseBody);
        Assert.True(await Context.Image.AnyAsync());
    }
}