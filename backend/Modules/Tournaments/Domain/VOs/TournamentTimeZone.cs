using CSharpFunctionalExtensions;
using SharedKernel;

namespace Tournaments.Domain.VOs;

public readonly record struct TournamentTimeZone
{
    public const string DEFAULT = "Europe/Kyiv";
    public const int MAX_LENGTH = 96;

    private TournamentTimeZone(string value)
    {
        Value = value;
    }

    public string Value { get; }

    public static Result<TournamentTimeZone, Error> Create(string? value)
    {
        string timeZone = string.IsNullOrWhiteSpace(value) ? DEFAULT : value.Trim();

        if (timeZone.Length > MAX_LENGTH)
        {
            return Error.Validation("tournament.timeZone.tooLong", $"Time zone must be {MAX_LENGTH} characters or fewer.", "timeZone");
        }

        try
        {
            _ = TimeZoneInfo.FindSystemTimeZoneById(timeZone);
        }
        catch (TimeZoneNotFoundException)
        {
            return Error.Validation("tournament.timeZone.invalid", "Time zone is invalid.", "timeZone");
        }
        catch (InvalidTimeZoneException)
        {
            return Error.Validation("tournament.timeZone.invalid", "Time zone is invalid.", "timeZone");
        }

        return new TournamentTimeZone(timeZone);
    }

    public static TournamentTimeZone FromDatabase(string value) => new(value);

    public override string ToString() => Value;
}
