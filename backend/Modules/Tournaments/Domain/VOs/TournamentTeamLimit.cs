using CSharpFunctionalExtensions;
using SharedKernel;

namespace Tournaments.Domain.VOs;

public readonly record struct TournamentTeamLimit
{
    private TournamentTeamLimit(int value)
    {
        Value = value;
    }

    public int Value { get; }

    public static Result<TournamentTeamLimit, Error> Create(int value) =>
        value > 0
            ? new TournamentTeamLimit(value)
            : Error.Validation("tournament.maxTeams.invalid", "Max teams must be greater than zero.", "maxTeams");

    public static TournamentTeamLimit FromDatabase(int value) => new(value);
}
