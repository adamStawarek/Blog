using Blog.Domain.Events.Base;
using MediatR;

namespace Blog.Application.Events.Base;

public sealed record DomainEventNotification<TEvent>(TEvent DomainEvent) : INotification
    where TEvent : IDomainEvent;