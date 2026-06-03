using CSharpFunctionalExtensions;
using SharedKernel;

namespace TournamentTeams.Domain;

public sealed class TournamentTeamPlayer
{
    private TournamentTeamPlayer()
    {
    }

    private TournamentTeamPlayer(Guid id, Guid tournamentId, Guid tournamentTeamId, Guid playerId, bool isCaptain, string? tournamentPosition, DateTimeOffset createdAt)
    {
        Id = id;
        TournamentId = tournamentId;
        TournamentTeamId = tournamentTeamId;
        PlayerId = playerId;
        IsCaptain = isCaptain;
        TournamentPosition = tournamentPosition;
        CreatedAt = createdAt;
    }

    public Guid Id { get; private set; }
    public Guid TournamentId { get; private set; }
    public Guid TournamentTeamId { get; private set; }
    public Guid PlayerId { get; private set; }
    public bool IsCaptain { get; private set; }
    public string? TournamentPosition { get; private set; }
    public DateTimeOffset CreatedAt { get; private set; }

    public static Result<TournamentTeamPlayer, Error> Create(Guid tournamentId, Guid tournamentTeamId, Guid playerId, bool isCaptain, TimeProvider timeProvider)
    {
        if (tournamentId == Guid.Empty || tournamentTeamId == Guid.Empty || playerId == Guid.Empty)
        {
            return Error.Validation("tournamentTeamPlayer.invalid", "Tournament team player data is invalid.");
        }

        return new TournamentTeamPlayer(Guid.CreateVersion7(), tournamentId, tournamentTeamId, playerId, isCaptain, null, timeProvider.GetUtcNow());
    }

    public UnitResult<Error> SetTournamentPosition(string? position)
    {
        if (string.IsNullOrWhiteSpace(position))
        {
            TournamentPosition = null;
            return UnitResult.Success<Error>();
        }

        if (!Enum.TryParse(position.Trim(), ignoreCase: true, out TournamentPlayerPosition parsed))
        {
            return TournamentTeamErrors.PlayerPositionIsInvalid;
        }

        TournamentPosition = parsed.ToString();
        return UnitResult.Success<Error>();
    }
}

public enum TournamentPlayerPosition
{
    Setter,
    OutsideHitter,
    Opposite,
    MiddleBlocker,
    Libero,
    Universal,
}
