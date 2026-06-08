namespace TournamentTeams.Contracts;

public interface ITournamentTeamLookup
{
    Task<IReadOnlyList<Guid>> GetActiveTeamIdsAsync(Guid tournamentId, CancellationToken cancellationToken);
}
