namespace Players.Contracts.Requests;

public sealed record UpdatePlayerRequest(string FirstName, string LastName, DateOnly? BirthDate, string? Position);
