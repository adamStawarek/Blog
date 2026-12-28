using Blog.Application.Events.Base;
using Blog.Application.Jobs;
using Blog.Application.Options;
using Blog.Application.Services.Jobs;
using Blog.Domain.Entities;
using Blog.Domain.Entities.Base;
using Blog.Domain.Events;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace Blog.Application.Events;

public class CommentPublishedEventHandler : INotificationHandler<DomainEventNotification<CommentPublishedEvent>>
{
    private readonly IContext _context;
    private readonly IBackgroundJobProcessor _backgroundJobProcessor;
    private readonly BlogGeneralOptions _options;

    public CommentPublishedEventHandler(IContext context, IBackgroundJobProcessor backgroundJobProcessor, IOptions<BlogGeneralOptions> options)
    {
        _context = context;
        _backgroundJobProcessor = backgroundJobProcessor;
        _options = options.Value;
    }

    public async Task Handle(DomainEventNotification<CommentPublishedEvent> notification, CancellationToken cancellationToken)
    {
        var comment = await _context.Get<Comment>()
            .Select(x => new
            {
                x.Id,
                x.ArticleId,
                Article = x.Article.Title,
                CommentAuthor = x.Author.UserName,
                ParentCommentAuthorEmail = x.ParentComment!.Author.Email,
                ArticleAuthorEmail = x.Article.Author.Email,
            })
            .FirstAsync(x => x.Id == notification.DomainEvent.CommentId, cancellationToken);

        var articleLink = $"https://{_options.Domain}/articles/{comment.ArticleId.Value}";

        if (comment.ParentCommentAuthorEmail is not null)
        {
            _backgroundJobProcessor.Enqueue<IEmailJob, EmailJobParams>(new EmailJobParams
            {
                Email = comment.ParentCommentAuthorEmail,
                Subject = $"New reply to your comment on article '{comment.Article}'",
                Body = $"{comment.CommentAuthor} replied to your comment. Link to article: {articleLink}"
            });
        }
        else
        {
            _backgroundJobProcessor.Enqueue<IEmailJob, EmailJobParams>(new EmailJobParams
            {
                Email = comment.ArticleAuthorEmail!,
                Subject = $"New comment on your article '{comment.Article}'",
                Body = $"A new comment has been published on your article by {comment.CommentAuthor}. Link to article: {articleLink}"
            });
        }
    }
}