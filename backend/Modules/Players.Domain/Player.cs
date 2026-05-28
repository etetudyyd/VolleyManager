using CSharpFunctionalExtensions;
using SharedKernel;

namespace Players.Domain;

public sealed class Player
{
    private Player()
    {
        FirstName = string.Empty;
        LastName = string.Empty;
    }

    private Player(Guid id, Guid? userId, string firstName, string lastName, DateOnly? birthDate, PlayerPosition? position, DateTimeOffset createdAt)
    {
        Id = id;
        UserId = userId;
        FirstName = firstName;
        LastName = lastName;
        BirthDate = birthDate;
        Position = position;
        CreatedAt = createdAt;
        UpdatedAt = createdAt;
    }

    public Guid Id { get; private set; }
    public Guid? UserId { get; private set; }
    public string FirstName { get; private set; }
    public string LastName { get; private set; }
    public DateOnly? BirthDate { get; private set; }
    public PlayerPosition? Position { get; private set; }
    public DateTimeOffset CreatedAt { get; private set; }
    public DateTimeOffset UpdatedAt { get; private set; }

    public static Result<Player, Error> Create(Guid? userId, string firstName, string lastName, DateOnly? birthDate, string? position, TimeProvider timeProvider)
    {
        if (string.IsNullOrWhiteSpace(firstName))
        {
            return PlayerErrors.FirstNameIsRequired;
        }

        if (string.IsNullOrWhiteSpace(lastName))
        {
            return PlayerErrors.LastNameIsRequired;
        }

        if (!TryParsePosition(position, out PlayerPosition? parsedPosition))
        {
            return PlayerErrors.PositionIsInvalid;
        }

        DateTimeOffset now = timeProvider.GetUtcNow();

        return new Player(Guid.CreateVersion7(), userId, firstName.Trim(), lastName.Trim(), birthDate, parsedPosition, now);
    }

    public UnitResult<Error> Update(string firstName, string lastName, DateOnly? birthDate, string? position, TimeProvider timeProvider)
    {
        if (string.IsNullOrWhiteSpace(firstName))
        {
            return PlayerErrors.FirstNameIsRequired;
        }

        if (string.IsNullOrWhiteSpace(lastName))
        {
            return PlayerErrors.LastNameIsRequired;
        }

        if (!TryParsePosition(position, out PlayerPosition? parsedPosition))
        {
            return PlayerErrors.PositionIsInvalid;
        }

        FirstName = firstName.Trim();
        LastName = lastName.Trim();
        BirthDate = birthDate;
        Position = parsedPosition;
        UpdatedAt = timeProvider.GetUtcNow();

        return UnitResult.Success<Error>();
    }

    private static bool TryParsePosition(string? value, out PlayerPosition? position)
    {
        position = null;

        if (string.IsNullOrWhiteSpace(value))
        {
            return true;
        }

        if (!Enum.TryParse(value.Trim(), ignoreCase: true, out PlayerPosition parsed))
        {
            return false;
        }

        position = parsed;
        return true;
    }
}

public enum PlayerPosition
{
    Setter,
    OutsideHitter,
    Opposite,
    MiddleBlocker,
    Libero,
    Universal,
}

public static class PlayerErrors
{
    public static Error FirstNameIsRequired =>
        Error.Validation("player.firstName.required", "Player first name is required.", "firstName");

    public static Error LastNameIsRequired =>
        Error.Validation("player.lastName.required", "Player last name is required.", "lastName");

    public static Error PositionIsInvalid =>
        Error.Validation("player.position.invalid", "Player position is invalid.", "position");

    public static Error NotFound(Guid id) =>
        Error.NotFound("player.notFound", $"Player '{id}' was not found.", "id");
}
