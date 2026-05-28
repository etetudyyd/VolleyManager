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

    public static Result<TournamentTeamLimit, Error> Create(int value)
    {
        if(value < 4)
            return Error.Validation("tournament.Teams.invalid", "Min teams must be greater than 4.", "Teams");

        return new TournamentTeamLimit(value);
    }
       

    public static TournamentTeamLimit FromDatabase(int value) => new(value);
}
