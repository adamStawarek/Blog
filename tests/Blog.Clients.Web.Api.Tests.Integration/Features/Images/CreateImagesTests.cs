using Blog.Application.Options;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using System.Net;

namespace Blog.Clients.Web.Api.Tests.Integration.Features.Images;

public class CreateImagesTests : TestBase
{
    public CreateImagesTests(BlogApplicationFactory factory) : base(factory)
    {
    }

    [Fact]
    public async Task Should_Return200OkAndSaveImageOnDisk_When_EndpointIsCalled()
    {
        // Arrange
        var environment = ServiceScope.ServiceProvider.GetRequiredService<IWebHostEnvironment>();
        var options = ServiceScope.ServiceProvider.GetRequiredService<IOptions<BlogGeneralOptions>>();

        byte[] content = [1, 2, 3];

        using var form = new MultipartFormDataContent
        {
            { new ByteArrayContent(content), "files", "image.png" }
        };

        // Act
        var response = await Client.PostAsync("/api/images", form);

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var urls = await response.Content.ReadFromJsonAsync<string[]>();
        var url = Assert.Single(urls!);

        var path = Path.Combine(environment.ContentRootPath, options.Value.ImagesDirectory, Path.GetFileName(url));

        try
        {
            Assert.Equal(content, await File.ReadAllBytesAsync(path));
            Assert.Equal(content, await Client.GetByteArrayAsync(url));
        }
        finally
        {
            File.Delete(path);
        }
    }
}