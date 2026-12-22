namespace Blog.Application.Options;

public class BlogGeneralOptions
{
    public const string Key = "General";

    public required string Domain { get; set; }
    public required string ImagesDirectory { get; set; }
    public required string ImagesPrefix { get; set; } = "/media";
    public long MaxImageBytes { get; set; } = 1024 * 1024;
}