using Blog.Application.Options;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using System.Net;

namespace Blog.Clients.Web.Api.Tests.Integration.Features.Images;

public class GetImageTests : TestBase
{
    public GetImageTests(BlogApplicationFactory factory) : base(factory)
    {
    }

    [Fact]
    public async Task Should_ReturnImageWithCacheHeaders_When_FileIsRequested()
    {
        // Arrange
        var environment = ServiceScope.ServiceProvider.GetRequiredService<IWebHostEnvironment>();
        var options = ServiceScope.ServiceProvider.GetRequiredService<IOptions<BlogGeneralOptions>>();

        var fileName = $"{Guid.NewGuid()}.png";
        var path = Path.Combine(environment.ContentRootPath, options.Value.ImagesDirectory, fileName);

        await File.WriteAllBytesAsync(path, [1, 2, 3]);

        try
        {
            // Act
            var response = await Client.GetAsync($"{options.Value.ImagesPrefix}/{fileName}");

            // Assert
            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
            Assert.Equal("image/png", response.Content.Headers.ContentType?.MediaType);
            Assert.True(response.Headers.CacheControl?.Public);
            Assert.Equal(TimeSpan.FromDays(365), response.Headers.CacheControl?.MaxAge);
        }
        finally
        {
            File.Delete(path);
        }
    }
}