using Core.Events;

namespace Auth.Contracts.Events;

public sealed record UserRegisteredEvent(
    Guid UserId,
    string Email,
    string FirstName,
    string LastName) : IIntegrationEvent;
