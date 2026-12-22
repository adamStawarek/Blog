using Blog.Application.Jobs;
using Blog.Application.Options;
using Blog.Application.Services.Jobs;
using Blog.Clients.Web.Api.Auth;
using Blog.Domain.Entities;
using Blog.Infrastructure.Database;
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
        public Validator(IOptions<BlogGeneralOptions> options)
        {
            var maxImageBytes = options.Value.MaxImageBytes;

            RuleFor(c => c.Files)
              .NotEmpty()
              .WithMessage("At least one file is required.");

            RuleFor(c => c.Files)
              .Must(files => files.All(file => file.Length > 0))
              .WithMessage("All files must be non-empty.");

            RuleFor(c => c.Files)
              .Must(files => files.All(file => file.Length <= maxImageBytes))
              .WithMessage($"Each file must not exceed {maxImageBytes / 1024} KB.");

            RuleFor(c => c.Files)
              .Must(files => files.All(file => Path.GetFileNameWithoutExtension(file.FileName).Length is > 0 and <= 200))
              .WithMessage("All file names must have between 1 and 200 characters.");

            RuleFor(c => c.Files)
              .Must(files => files.All(file => Image.AllowedExtensions.Contains(Path.GetExtension(file.FileName).ToLowerInvariant())))
              .WithMessage("All files must be of an allowed type.");
        }
    }

    public sealed class Handler : IRequestHandler<Command, Result<string[]>>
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

        public async Task<Result<string[]>> Handle(Command request, CancellationToken cancellationToken)
        {
            var images = new List<Image>(request.Files.Count);

            try
            {
                foreach (var file in request.Files)
                {
                    var image = new Image
                    {
                        Name = Path.GetFileNameWithoutExtension(file.FileName),
                        FileName = Guid.NewGuid() + Path.GetExtension(file.FileName).ToLowerInvariant(),
                        Bytes = file.Length
                    };

                    images.Add(image);

                    using var stream = new FileStream(GetPath(image), FileMode.Create);
                    await file.CopyToAsync(stream, cancellationToken);
                }

                await _context.Image.AddRangeAsync(images, cancellationToken);

                await _context.SaveChangesAsync(cancellationToken);
            }
            catch
            {
                // Do not leave files on disk that are not registered in the database
                images.ForEach(x => File.Delete(GetPath(x)));

                throw;
            }

            return Result.Ok(images.Select(x => $"{_options.ImagesPrefix}/{x.FileName}").ToArray());
        }

        private string GetPath(Image image) =>
            Path.Combine(_environment.ContentRootPath, _options.ImagesDirectory, image.FileName);
    }
}

public class CreateImageEndpoint : ICarterModule
{
    public void AddRoutes(IEndpointRouteBuilder app) => app
        .MapPost("api/images", async ([FromForm] IFormFileCollection files, ISender sender, IBackgroundJobProcessor jobProcessor) =>
        {
            var result = await sender.Send(new Command
            {
                Files = files
            });

            if (result.IsFailed)
            {
                return Results.BadRequest();
            }

            jobProcessor.Enqueue<IImagesBackupJob>();

            return Results.Ok(result.Value);
        })
        .RequireAuthorization(BlogAuthPolicies.AdminAccess)
        .DisableAntiforgery()
        .WithTags("Images")
        .WithName("CreateImage")
        .Accepts<IFormFileCollection>("multipart/form-data")
        .Produces<string[]>();
}