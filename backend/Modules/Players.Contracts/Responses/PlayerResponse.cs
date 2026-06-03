namespace Players.Contracts.Responses;

public sealed record PlayerResponse(Guid Id, Guid? UserId, string FirstName, string LastName, DateOnly? BirthDate, string? Position, string? Gender, int? HeightCm);
