namespace Players.Contracts.Requests;

public sealed record CreatePlayerRequest(Guid? UserId, string FirstName, string LastName, DateOnly? BirthDate, string? Position);
