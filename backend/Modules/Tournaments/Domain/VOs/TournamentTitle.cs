using CSharpFunctionalExtensions;
using SharedKernel;

namespace Tournaments.Domain.VOs;

public readonly record struct TournamentTitle
{
    public const int MAX_LENGTH = 160;

    private TournamentTitle(string value)
    {
        Value = value;
    }

    public string Value { get; }

    public static Result<TournamentTitle, Error> Create(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return TournamentErrors.TitleIsRequired;
        }

        string trimmed = value.Trim();

        if (trimmed.Length > MAX_LENGTH)
        {
            return Error.Validation("tournament.title.tooLong", $"Tournament title must be {MAX_LENGTH} characters or fewer.", "title");
        }

        return new TournamentTitle(trimmed);
    }

    public static TournamentTitle FromDatabase(string value) => new(value);

    public override string ToString() => Value;
}
