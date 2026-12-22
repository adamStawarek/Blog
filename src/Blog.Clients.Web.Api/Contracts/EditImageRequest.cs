namespace Blog.Clients.Web.Api.Contracts;

public class EditImageRequest
{
    public required string Name { get; set; }
    public string? AltText { get; set; }
}