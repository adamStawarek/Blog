using Blog.Application.Services.Email;
using System.Collections.Concurrent;

namespace Blog.Clients.Web.Api.Tests.Integration.Mocks;

internal class EmailSenderMock : IEmailSender
{
    private readonly ConcurrentQueue<SentEmail> _sentEmails = new();

    public IReadOnlyCollection<SentEmail> SentEmails => _sentEmails;

    public Task SendAsync(string receiver, string subject, string message, CancellationToken cancellationToken = default)
    {
        _sentEmails.Enqueue(new SentEmail(receiver, subject, message));

        return Task.CompletedTask;
    }

    internal sealed record SentEmail(string Receiver, string Subject, string Message);
}