using Microsoft.EntityFrameworkCore;
using TournamentTeams.Contracts;
using TournamentTeams.Domain;

namespace TournamentTeams.Infrastructure.Persistence;

public sealed class TournamentTeamLookup : ITournamentTeamLookup
{
    private readonly TournamentTeamsDbContext _dbContext;

    public TournamentTeamLookup(TournamentTeamsDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<IReadOnlyList<Guid>> GetActiveTeamIdsAsync(Guid tournamentId, CancellationToken cancellationToken)
    {
        return await _dbContext.TournamentTeams
            .AsNoTracking()
            .Where(team =>
                team.TournamentId == tournamentId
                && team.Status != TournamentTeamStatus.Rejected
                && team.Status != TournamentTeamStatus.Cancelled)
            .OrderBy(team => team.Name)
            .Select(team => team.Id)
            .ToListAsync(cancellationToken);
    }
}
