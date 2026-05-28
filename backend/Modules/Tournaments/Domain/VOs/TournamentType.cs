using CSharpFunctionalExtensions;
using SharedKernel;

namespace Tournaments.Domain.VOs;

public readonly record struct TournamentType
{
    private TournamentType(string value)
    {
        Value = value;
    }

    public string Value { get; }

    public static Result<TournamentType, Error> Create(string value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return GeneralErrors.ValueIsRequired(nameof(TournamentType));
        }

        string normalized = value.Trim().ToUpperInvariant();

        switch (normalized)
        {
            case nameof(TournamentTypes.MIX):
            case nameof(TournamentTypes.MEN):
            case nameof(TournamentTypes.WOMEN):
                return new TournamentType(normalized);

            default:
                return GeneralErrors.ValueIsInvalid(value);
        }
    }

    public static TournamentType FromDatabase(string value) => new(value);

    public override string ToString() => Value;
}

public enum TournamentTypes
{
    MIX = 0,
    MEN = 1,
    WOMEN = 2
}