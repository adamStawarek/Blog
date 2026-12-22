using Blog.Application.Options;
using Blog.Clients.Web.Api.Auth;
using Blog.Clients.Web.Api.Contracts;
using Blog.Infrastructure.Database;
using Carter;
using FluentResults;
using FluentValidation;
using Mapster;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using static Blog.Clients.Web.Api.Features.Images.GetImageList;

namespace Blog.Clients.Web.Api.Features.Images;

public static class GetImageList
{
    public sealed class Query : IRequest<Result<Response>>
    {
        public int Page { get; set; }
        public int ItemsPerPage { get; set; }
        public string? Name { get; set; }
    }

    internal sealed class Response
    {
        public long TotalItems { get; set; }
        public int TotalPages { get; set; }
        public int CurrentPage { get; set; }
        public ICollection<ImageItem> Items { get; set; } = null!;

        public sealed class ImageItem
        {
            public Guid Id { get; set; }
            public string Name { get; set; } = null!;
            public string Url { get; set; } = null!;
            public string? AltText { get; set; }
            public long Bytes { get; set; }
            public DateTime Date { get; set; }
        }
    }

    internal sealed class Validator : AbstractValidator<Query>
    {
        public Validator()
        {
            RuleFor(x => x.ItemsPerPage).InclusiveBetween(1, 50);
            RuleFor(x => x.Page).GreaterThanOrEqualTo(0);
        }
    }

    internal sealed class Handler : IRequestHandler<Query, Result<Response>>
    {
        private readonly BlogDbContext _context;
        private readonly BlogGeneralOptions _options;

        public Handler(BlogDbContext context, IOptions<BlogGeneralOptions> options)
        {
            _context = context;
            _options = options.Value;
        }

        public async Task<Result<Response>> Handle(Query request, CancellationToken cancellationToken)
        {
            var query = _context.Image.AsNoTracking();

            if (!string.IsNullOrWhiteSpace(request.Name))
            {
                var name = request.Name.Trim();

                query = query.Where(x => x.Name.Contains(name));
            }

            var total = await query.CountAsync(cancellationToken);

            var urlPrefix = $"{_options.ImagesPrefix}/";

            // Images uploaded together share the creation date, so the id keeps paging stable
            var images = await query
                .OrderByDescending(x => x.Meta_CreatedDate)
                .ThenBy(x => x.Id)
                .Skip(request.Page * request.ItemsPerPage)
                .Take(request.ItemsPerPage)
                .Select(x => new Response.ImageItem
                {
                    Id = x.Id,
                    Name = x.Name,
                    Url = urlPrefix + x.FileName,
                    AltText = x.AltText,
                    Bytes = x.Bytes,
                    Date = x.Meta_CreatedDate.Date
                })
                .ToListAsync(cancellationToken);

            return Result.Ok(new Response
            {
                TotalItems = total,
                TotalPages = (int)Math.Ceiling(total / (double)request.ItemsPerPage),
                CurrentPage = request.Page,
                Items = images
            });
        }
    }
}

public class GetImagesEndpoint : ICarterModule
{
    public void AddRoutes(IEndpointRouteBuilder app) => app
        .MapGet("api/images", async ([AsParameters] GetImageListRequest request, ISender sender) =>
        {
            var query = request.Adapt<Query>();

            var result = await sender.Send(query);

            if (result.IsFailed)
            {
                return Results.BadRequest();
            }

            var response = result.Value.Adapt<GetImageListResponse>();

            return Results.Ok(response);
        })
        .RequireAuthorization(BlogAuthPolicies.AdminAccess)
        .WithTags("Images")
        .WithName("GetImages")
        .Produces<GetImageListResponse>();
}