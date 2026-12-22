using Blog.Domain.Entities;
using Blog.Infrastructure.Database;
using Cocona;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Blog.Clients.Cli.Commands;

public class ImageCommands(IServiceProvider serviceProvider)
{
    /// <summary>
    /// Registers image files that exist on disk but not in the database. Safe to run repeatedly.
    /// </summary>
    [Command("import")]
    public async Task ImportImagesAsync([Option] string directory)
    {
        var context = serviceProvider.GetRequiredService<BlogDbContext>();

        // Include soft deleted images, so they are not brought back by the import
        var knownFileNames = await context.Image
            .IgnoreQueryFilters()
            .Select(x => x.FileName)
            .ToListAsync();

        var images = new DirectoryInfo(directory)
            .EnumerateFiles()
            .Where(x => Image.AllowedExtensions.Contains(x.Extension.ToLowerInvariant()))
            .ExceptBy(knownFileNames, x => x.Name, StringComparer.OrdinalIgnoreCase)
            .Select(x => new Image
            {
                Name = Path.GetFileNameWithoutExtension(x.Name),
                FileName = x.Name,
                Bytes = x.Length
            })
            .ToList();

        await context.Image.AddRangeAsync(images);

        await context.SaveChangesAsync();

        Console.WriteLine($"Imported {images.Count} image(s).");
    }
}