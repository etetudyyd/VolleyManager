using CSharpFunctionalExtensions;
using Microsoft.Extensions.DependencyInjection;
using SharedKernel;

namespace Core.Events;

public sealed class InProcessIntegrationEventPublisher : IIntegrationEventPublisher
{
    private readonly IServiceProvider _serviceProvider;

    public InProcessIntegrationEventPublisher(IServiceProvider serviceProvider)
    {
        _serviceProvider = serviceProvider;
    }

    public async Task<UnitResult<Error>> PublishAsync<TEvent>(
        TEvent integrationEvent,
        CancellationToken cancellationToken)
        where TEvent : IIntegrationEvent
    {
        IEnumerable<IIntegrationEventHandler<TEvent>> handlers =
            _serviceProvider.GetServices<IIntegrationEventHandler<TEvent>>();

        foreach (IIntegrationEventHandler<TEvent> handler in handlers)
        {
            UnitResult<Error> result = await handler.Handle(integrationEvent, cancellationToken);
            if (result.IsFailure)
            {
                return result;
            }
        }

        return UnitResult.Success<Error>();
    }
}
