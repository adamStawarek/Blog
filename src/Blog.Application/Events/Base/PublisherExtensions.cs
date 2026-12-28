using Blog.Domain.Events.Base;
using MediatR;

namespace Blog.Application.Events.Base;

public static class PublisherExtensions
{
    public static Task PublishDomainEvent<TEvent>(this IPublisher publisher, TEvent domainEvent, CancellationToken cancellationToken = default)
        where TEvent : IDomainEvent
        => publisher.Publish(new DomainEventNotification<TEvent>(domainEvent), cancellationToken);
}