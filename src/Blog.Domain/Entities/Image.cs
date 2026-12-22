using Blog.Domain.Entities.Base;

namespace Blog.Domain.Entities;

public class Image : EntityBase<Image>
{
    public static readonly IReadOnlyList<string> AllowedExtensions = [".jpg", ".jpeg", ".png", ".gif"];

    public string Name { get; set; } = null!;
    public string FileName { get; set; } = null!;
    public string? AltText { get; set; }
    public long Bytes { get; set; }
    public DateTimeOffset? BackedUpAt { get; set; }
}