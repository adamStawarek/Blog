using Blog.Application.Options;
using Carter;
using FluentResults;
using FluentValidation;
using MediatR;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;
using static Blog.Clients.Web.Api.Features.Images.CreateImages;

namespace Blog.Clients.Web.Api.Features.Images;

public static class CreateImages
{
    public sealed class Command : IRequest<Result<string[]>>
    {
        public IFormFileCollection Files { get; set; } = null!;
    }

    public sealed class Validator : AbstractValidator<Command>
    {
        public Validator()
        {
            RuleFor(c => c.Files)
              .NotEmpty()
              .WithMessage("At least one file is required.");

            RuleFor(c => c.Files)
              .Must(files => files.All(file => file.Length > 0))
              .WithMessage("All files must be non-empty.");

            var allowedExtensions = new[] { ".jpg", ".jpeg", ".png", ".gif" };

            RuleFor(c => c.Files)
              .Must(files => files.All(file => allowedExtensions.Contains(Path.GetExtension(file.FileName).ToLowerInvariant())))
              .WithMessage("All files must be of an allowed type.");
        }
    }

    public sealed class Handler : IRequestHandler<Command, Result<string[]>>
    {
        private readonly BlogGeneralOptions _options;

        public Handler(IOptions<BlogGeneralOptions> options)
        {
            _options = options.Value;
        }

        public async Task<Result<string[]>> Handle(Command request, CancellationToken cancellationToken)
        {
            var urls = new List<string>(request.Files.Count);

            foreach (var file in request.Files)
            {
                var fileName = Guid.NewGuid().ToString() + Path.GetExtension(file.FileName);

                var path = Path.Combine(_options.ImagesDirectory, fileName);

                using var stream = new FileStream(path, FileMode.Create);
                await file.CopyToAsync(stream, cancellationToken);

                urls.Add($"{_options.ImagesPrefix}/{fileName}");
            }

            return Result.Ok(urls.ToArray());
        }
    }
}

public class CreateImageEndpoint : ICarterModule
{
    public void AddRoutes(IEndpointRouteBuilder app) => app
        .MapPost("api/images", async ([FromForm] IFormFileCollection files, ISender sender) =>
        {
            var result = await sender.Send(new Command
            {
                Files = files
            });

            if (result.IsFailed)
            {
                return Results.BadRequest();
            }

            return Results.Ok(result.Value);
        })
        .AllowAnonymous()
        .DisableAntiforgery()
        .WithTags("Images")
        .WithName("CreateImage")
        .Accepts<IFormFileCollection>("multipart/form-data")
        .Produces<string[]>();
}