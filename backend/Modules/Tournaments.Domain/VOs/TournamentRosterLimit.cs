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
        value is >= 5 and <= 11
            ? new TournamentRosterLimit(value)
            : Error.Validation("tournament.playersPerTeamValid.invalid", "Players per team must be greater than 5 and less then 11.", "PlayersPerTeam");

    public static TournamentRosterLimit FromDatabase(int value) => new(value);
}
