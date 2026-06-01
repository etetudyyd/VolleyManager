using CSharpFunctionalExtensions;
using SharedKernel;

namespace Core.Events;

public interface IIntegrationEventHandler<in TEvent>
    where TEvent : IIntegrationEvent
{
    Task<UnitResult<Error>> Handle(TEvent integrationEvent, CancellationToken cancellationToken);
}
