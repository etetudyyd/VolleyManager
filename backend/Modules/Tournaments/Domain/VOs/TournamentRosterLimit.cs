using CSharpFunctionalExtensions;
using SharedKernel;

namespace Tournaments.Domain.VOs;

public readonly record struct TournamentRosterLimit
{
    private TournamentRosterLimit(int value)
    {
        Value = value;
    }

    public int Value { get; }

    public static Result<TournamentRosterLimit, Error> Create(int value) =>
        value > 0
            ? new TournamentRosterLimit(value)
            : Error.Validation("tournament.maxPlayersPerTeam.invalid", "Max players per team must be greater than zero.", "maxPlayersPerTeam");

    public static TournamentRosterLimit FromDatabase(int value) => new(value);
}
