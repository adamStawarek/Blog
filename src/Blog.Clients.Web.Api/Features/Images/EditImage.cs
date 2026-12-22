using Blog.Clients.Web.Api.Auth;
using Blog.Clients.Web.Api.Contracts;
using Blog.Domain.Exceptions;
using Blog.Infrastructure.Database;
using Carter;
using FluentResults;
using FluentValidation;
using Mapster;
using MediatR;
using Microsoft.EntityFrameworkCore;
using static Blog.Clients.Web.Api.Features.Images.EditImage;

namespace Blog.Clients.Web.Api.Features.Images;

public static class EditImage
{
    public sealed class Command : IRequest<Result>
    {
        public Guid ImageId { get; set; }
        public string Name { get; set; } = default!;
        public string? AltText { get; set; }
    }

    public sealed class Validator : AbstractValidator<Command>
    {
        public Validator()
        {
            RuleFor(c => c.Name)
                .NotEmpty()
                .MaximumLength(200);

            RuleFor(c => c.AltText)
                .MaximumLength(400);
        }
    }

    public sealed class Handler : IRequestHandler<Command, Result>
    {
        private readonly BlogDbContext _context;

        public Handler(BlogDbContext context)
        {
            _context = context;
        }

        public async Task<Result> Handle(Command request, CancellationToken cancellationToken)
        {
            var image = await _context.Image
                .FirstAsync(x => x.Id == request.ImageId, cancellationToken);

            image.Name = request.Name;
            image.AltText = request.AltText;

            await _context.SaveChangesAsync(cancellationToken);

            return Result.Ok();
        }
    }
}

public class EditImageEndpoint : ICarterModule
{
    public void AddRoutes(IEndpointRouteBuilder app) => app
        .MapPut("api/images/{id}", async (Guid id, EditImageRequest request, ISender sender) =>
        {
            var command = request.Adapt<Command>();

            command.ImageId = id;

            var result = await sender.Send(command);

            if (result.IsFailed)
            {
                return Results.BadRequest();
            }

            return Results.Ok();
        })
        .RequireAuthorization(BlogAuthPolicies.AdminAccess)
        .WithTags("Images")
        .WithName("EditImage");
}