using Blog.Application.Jobs;
using Blog.Application.Options;
using Blog.Application.Services.CurrentTime;
using Blog.Application.Services.FileStorage;
using Blog.Infrastructure.Database;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using System.IO.Compression;

namespace Blog.Clients.Jobs.Jobs;

public class ImagesBackupJob : IImagesBackupJob
{
    private readonly BlogDbContext _context;
    private readonly BlogGeneralOptions _options;
    private readonly IFileStorage _fileStorage;
    private readonly IWebHostEnvironment _environment;
    private readonly ICurrentTimeProvider _currentTimeProvider;
    private readonly ILogger<ImagesBackupJob> _logger;

    public ImagesBackupJob(
        BlogDbContext context,
        IOptions<BlogGeneralOptions> options,
        IFileStorage fileStorage,
        IWebHostEnvironment environment,
        ICurrentTimeProvider currentTimeProvider,
        ILogger<ImagesBackupJob> logger)
    {
        _context = context;
        _options = options.Value;
        _fileStorage = fileStorage;
        _environment = environment;
        _currentTimeProvider = currentTimeProvider;
        _logger = logger;
    }

    public async Task ExecuteAsync(CancellationToken cancellationToken = default)
    {
        var fileNames = await _context.Image
            .Select(x => x.FileName)
            .ToListAsync(cancellationToken);

        // Kept on disk instead of in memory, because the archive contains all images
        using var archiveStream = new FileStream(
            Path.Combine(Path.GetTempPath(), Path.GetRandomFileName()),
            FileMode.CreateNew,
            FileAccess.ReadWrite,
            FileShare.None,
            bufferSize: 81920,
            FileOptions.Asynchronous | FileOptions.DeleteOnClose);

        var archivedFileNames = ArchiveImages(archiveStream, fileNames, cancellationToken);

        if (archivedFileNames.Count == 0)
        {
            return;
        }

        archiveStream.Position = 0;

        DateTimeOffset? backedUpAt = _currentTimeProvider.Now();

        var timestamp = $"{backedUpAt:yyyyMMddHHmmss}";

        await _fileStorage.UploadFileAsync($"Images_{timestamp}.zip", archiveStream, "application/zip");

        // Bypasses the audit interceptor, a backup is not a modification of the image
        await _context.Image
            .Where(x => archivedFileNames.Contains(x.FileName))
            .ExecuteUpdateAsync(x => x.SetProperty(i => i.BackedUpAt, backedUpAt), cancellationToken);
    }

    private List<string> ArchiveImages(
        Stream archiveStream, List<string> fileNames, CancellationToken cancellationToken)
    {
        var archivedFileNames = new List<string>(fileNames.Count);

        // The archive is complete only after it is disposed
        using var archive = new ZipArchive(archiveStream, ZipArchiveMode.Create, leaveOpen: true);

        foreach (var fileName in fileNames)
        {
            cancellationToken.ThrowIfCancellationRequested();

            var path = Path.Combine(_environment.ContentRootPath, _options.ImagesDirectory, fileName);

            if (!File.Exists(path))
            {
                _logger.LogWarning("Image {FileName} was not backed up, because {Path} does not exist", fileName, path);
                continue;
            }

            // Images are already compressed, so a higher level would only take more time
            archive.CreateEntryFromFile(path, fileName, CompressionLevel.Fastest);
            archivedFileNames.Add(fileName);
        }

        return archivedFileNames;
    }
}