using CSharpFunctionalExtensions;
using SharedKernel;

namespace Tournaments.Domain.VOs;

public readonly record struct Currency
{
    public const int LENGTH = 3;

    private Currency(string value)
    {
        Value = value;
    }

    public string Value { get; }

    public static Result<Currency, Error> Create(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return TournamentErrors.CurrencyIsRequired;
        }

        string normalized = value.Trim().ToUpperInvariant();

        return normalized.Length == LENGTH && normalized.All(char.IsAsciiLetterUpper)
            ? new Currency(normalized)
            : Error.Validation("tournament.currency.invalid", "Currency must be a 3-letter ISO code.", "currency");
    }

    public static Currency FromDatabase(string value) => new(value);

    public override string ToString() => Value;
}
