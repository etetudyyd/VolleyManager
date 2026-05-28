using CSharpFunctionalExtensions;
using SharedKernel;

namespace Tournaments.Domain.VOs;

public readonly record struct TournamentGroupsLimit
{
    private TournamentGroupsLimit(int value)
    {
        Value = value;
    }

    public int Value { get; }

    public static Result<TournamentGroupsLimit, Error> Create(int value) =>
        value is >= 1 and <= 4
            ? new TournamentGroupsLimit(value)
            : Error.Validation("tournament.playersPerTeamValid.invalid", "Players per team must be greater than 5 and less then 11.", "PlayersPerTeam");

    public static TournamentGroupsLimit FromDatabase(int value) => new(value);
}