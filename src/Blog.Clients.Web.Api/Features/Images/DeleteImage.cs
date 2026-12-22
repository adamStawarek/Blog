using Blog.Application.Options;
using Blog.Clients.Web.Api.Auth;
using Blog.Domain.Exceptions;
using Blog.Infrastructure.Database;
using Carter;
using FluentResults;
using FluentValidation;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using static Blog.Clients.Web.Api.Features.Images.DeleteImage;

namespace Blog.Clients.Web.Api.Features.Images;

public static class DeleteImage
{
    public sealed class Command : IRequest<Result>
    {
        public Guid ImageId { get; set; }
    }

    public sealed class Validator : AbstractValidator<Command>
    {
        public Validator()
        {
            RuleFor(c => c.ImageId)
                .NotEmpty();
        }
    }

    public sealed class Handler : IRequestHandler<Command, Result>
    {
        private readonly BlogDbContext _context;
        private readonly BlogGeneralOptions _options;
        private readonly IWebHostEnvironment _environment;

        public Handler(BlogDbContext context, IOptions<BlogGeneralOptions> options, IWebHostEnvironment environment)
        {
            _context = context;
            _options = options.Value;
            _environment = environment;
        }

        public async Task<Result> Handle(Command request, CancellationToken cancellationToken)
        {
            var image = await _context.Image
                .FirstAsync(x => x.Id == request.ImageId, cancellationToken);

            var articleTitles = await _context.Article
                .Where(x => x.Content.Contains(image.FileName))
                .Select(x => x.Title)
                .ToListAsync(cancellationToken);

            if (articleTitles.Count > 0)
            {
                throw new DomainException($"Image is used in articles: {string.Join(", ", articleTitles)}.");
            }

            _context.Image.Remove(image);

            await _context.SaveChangesAsync(cancellationToken);

            // The file goes last, so a failed save never leaves a listed image without its file
            File.Delete(Path.Combine(_environment.ContentRootPath, _options.ImagesDirectory, image.FileName));

            return Result.Ok();
        }
    }
}

public class DeleteImageEndpoint : ICarterModule
{
    public void AddRoutes(IEndpointRouteBuilder app) => app
        .MapDelete("api/images/{id}", async (Guid id, ISender sender) =>
        {
            var result = await sender.Send(new Command
            {
                ImageId = id
            });

            if (result.IsFailed)
            {
                return Results.BadRequest();
            }

            return Results.Ok();
        })
        .RequireAuthorization(BlogAuthPolicies.AdminAccess)
        .WithTags("Images")
        .WithName("DeleteImage");
}