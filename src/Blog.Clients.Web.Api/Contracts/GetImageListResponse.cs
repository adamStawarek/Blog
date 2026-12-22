using Blog.Clients.Web.Api.Contracts.Base;

namespace Blog.Clients.Web.Api.Contracts;

public class GetImageListResponse : PageableResponse<GetImageListResponse.ImageItem>
{
    public sealed record ImageItem
    {
        public required Guid Id { get; set; }
        public required string Name { get; set; }
        public required string Url { get; set; }
        public string? AltText { get; set; }
        public required long Bytes { get; set; }
        public required DateTime Date { get; set; }
    }
}