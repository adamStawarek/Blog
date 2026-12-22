using Blog.Application.Options;
using Blog.Clients.Web.Api.Auth;
using Blog.Domain.Entities;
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

            RuleFor(c => c.Files)
              .Must(files => files.All(file => Image.AllowedExtensions.Contains(Path.GetExtension(file.FileName).ToLowerInvariant())))
              .WithMessage("All files must be of an allowed type.");
        }
    }

    public sealed class Handler : IRequestHandler<Command, Result<string[]>>
    {
        private readonly BlogGeneralOptions _options;
        private readonly IWebHostEnvironment _environment;

        public Handler(IOptions<BlogGeneralOptions> options, IWebHostEnvironment environment)
        {
            _options = options.Value;
            _environment = environment;
        }

        public async Task<Result<string[]>> Handle(Command request, CancellationToken cancellationToken)
        {
            var urls = new List<string>(request.Files.Count);

            foreach (var file in request.Files)
            {
                var fileName = Guid.NewGuid().ToString() + Path.GetExtension(file.FileName);

                var path = Path.Combine(_environment.ContentRootPath, _options.ImagesDirectory, fileName);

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
        .RequireAuthorization(BlogAuthPolicies.AdminAccess)
        .DisableAntiforgery()
        .WithTags("Images")
        .WithName("CreateImage")
        .Accepts<IFormFileCollection>("multipart/form-data")
        .Produces<string[]>();
}