using CSharpFunctionalExtensions;
using SharedKernel;

namespace Core.Events;

public interface IIntegrationEventPublisher
{
    Task<UnitResult<Error>> PublishAsync<TEvent>(
        TEvent integrationEvent,
        CancellationToken cancellationToken)
        where TEvent : IIntegrationEvent;
}
