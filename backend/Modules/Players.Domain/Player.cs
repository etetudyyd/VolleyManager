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

    private Player(Guid id, Guid? userId, string firstName, string lastName, DateOnly? birthDate, PlayerPosition? position, PlayerGender? gender, int? heightCm, DateTimeOffset createdAt)
    {
        Id = id;
        UserId = userId;
        FirstName = firstName;
        LastName = lastName;
        BirthDate = birthDate;
        Position = position;
        Gender = gender;
        HeightCm = heightCm;
        CreatedAt = createdAt;
        UpdatedAt = createdAt;
    }

    public Guid Id { get; private set; }
    public Guid? UserId { get; private set; }
    public string FirstName { get; private set; }
    public string LastName { get; private set; }
    public DateOnly? BirthDate { get; private set; }
    public PlayerPosition? Position { get; private set; }
    public PlayerGender? Gender { get; private set; }
    public int? HeightCm { get; private set; }
    public DateTimeOffset CreatedAt { get; private set; }
    public DateTimeOffset UpdatedAt { get; private set; }

    public static Result<Player, Error> Create(Guid? userId, string firstName, string lastName, DateOnly? birthDate, string? position, string? gender, int? heightCm, TimeProvider timeProvider)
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

        if (!TryParseGender(gender, out PlayerGender? parsedGender))
        {
            return PlayerErrors.GenderIsInvalid;
        }

        if (!IsValidBirthDate(birthDate, timeProvider))
        {
            return PlayerErrors.BirthDateIsInvalid;
        }

        if (heightCm is < 100 or > 250)
        {
            return PlayerErrors.HeightIsInvalid;
        }

        DateTimeOffset now = timeProvider.GetUtcNow();

        return new Player(Guid.CreateVersion7(), userId, firstName.Trim(), lastName.Trim(), birthDate, parsedPosition, parsedGender, heightCm, now);
    }

    public UnitResult<Error> Update(
        string firstName,
        string lastName,
        DateOnly? birthDate,
        string? position,
        string? gender,
        int? heightCm,
        TimeProvider timeProvider,
        bool allowIdentityFieldsChange = true)
    {
        if (string.IsNullOrWhiteSpace(firstName))
        {
            return PlayerErrors.FirstNameIsRequired;
        }

        if (string.IsNullOrWhiteSpace(lastName))
        {
            return PlayerErrors.LastNameIsRequired;
        }

        string trimmedFirstName = firstName.Trim();
        string trimmedLastName = lastName.Trim();

        if (!allowIdentityFieldsChange && !string.Equals(trimmedFirstName, FirstName, StringComparison.Ordinal))
        {
            return PlayerErrors.FirstNameCannotBeChanged;
        }

        if (!allowIdentityFieldsChange && !string.Equals(trimmedLastName, LastName, StringComparison.Ordinal))
        {
            return PlayerErrors.LastNameCannotBeChanged;
        }

        if (!TryParsePosition(position, out PlayerPosition? parsedPosition))
        {
            return PlayerErrors.PositionIsInvalid;
        }

        if (!TryParseGender(gender, out PlayerGender? parsedGender))
        {
            return PlayerErrors.GenderIsInvalid;
        }

        if (!IsValidBirthDate(birthDate, timeProvider))
        {
            return PlayerErrors.BirthDateIsInvalid;
        }

        if (!allowIdentityFieldsChange && BirthDate is not null && birthDate != BirthDate)
        {
            return PlayerErrors.BirthDateCannotBeChanged;
        }

        if (!allowIdentityFieldsChange && Gender is not null && parsedGender != Gender)
        {
            return PlayerErrors.GenderCannotBeChanged;
        }

        if (heightCm is < 100 or > 250)
        {
            return PlayerErrors.HeightIsInvalid;
        }

        FirstName = trimmedFirstName;
        LastName = trimmedLastName;
        BirthDate = birthDate;
        Position = parsedPosition;
        Gender = parsedGender;
        HeightCm = heightCm;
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

    private static bool TryParseGender(string? value, out PlayerGender? gender)
    {
        gender = null;

        if (string.IsNullOrWhiteSpace(value))
        {
            return true;
        }

        if (!Enum.TryParse(value.Trim(), ignoreCase: true, out PlayerGender parsed))
        {
            return false;
        }

        gender = parsed;
        return true;
    }

    private static bool IsValidBirthDate(DateOnly? birthDate, TimeProvider timeProvider)
    {
        if (birthDate is null)
        {
            return true;
        }

        DateOnly today = DateOnly.FromDateTime(timeProvider.GetUtcNow().UtcDateTime);
        return birthDate >= new DateOnly(1900, 1, 1) && birthDate <= today;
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

public enum PlayerGender
{
    Male,
    Female,
}

public static class PlayerErrors
{
    public static Error FirstNameIsRequired =>
        Error.Validation("player.firstName.required", "Player first name is required.", "firstName");

    public static Error FirstNameCannotBeChanged =>
        Error.Validation("player.firstName.immutable", "Player first name cannot be changed after registration.", "firstName");

    public static Error LastNameIsRequired =>
        Error.Validation("player.lastName.required", "Player last name is required.", "lastName");

    public static Error LastNameCannotBeChanged =>
        Error.Validation("player.lastName.immutable", "Player last name cannot be changed after registration.", "lastName");

    public static Error BirthDateIsRequired =>
        Error.Validation("player.birthDate.required", "Player birth date is required.", "birthDate");

    public static Error BirthDateIsInvalid =>
        Error.Validation("player.birthDate.invalid", "Player birth date is invalid.", "birthDate");

    public static Error BirthDateCannotBeChanged =>
        Error.Validation("player.birthDate.immutable", "Player birth date cannot be changed after it has been set.", "birthDate");

    public static Error PositionIsInvalid =>
        Error.Validation("player.position.invalid", "Player position is invalid.", "position");

    public static Error HeightIsInvalid =>
        Error.Validation("player.height.invalid", "Player height must be between 100 and 250 cm.", "heightCm");

    public static Error GenderIsInvalid =>
        Error.Validation("player.gender.invalid", "Player gender is invalid.", "gender");

    public static Error GenderIsRequired =>
        Error.Validation("player.gender.required", "Player gender is required.", "gender");

    public static Error GenderCannotBeChanged =>
        Error.Validation("player.gender.immutable", "Player gender cannot be changed after it has been set.", "gender");

    public static Error NotFound(Guid id) =>
        Error.NotFound("player.notFound", $"Player '{id}' was not found.", "id");
}
