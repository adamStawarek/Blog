using Blog.Clients.Web.Api.Contracts.Base;

namespace Blog.Clients.Web.Api.Contracts;

public class GetImageListRequest : PageableRequest
{
    public string? Name { get; set; }
}