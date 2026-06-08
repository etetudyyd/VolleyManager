using CSharpFunctionalExtensions;
using Matches.Application.Abstractions;
using Matches.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using SharedKernel;

namespace Matches.Infrastructure.Persistence;

public sealed class MatchScheduleRepository : IMatchScheduleRepository
{
    private readonly MatchesDbContext _dbContext;
    private readonly ILogger<MatchScheduleRepository> _logger;

    public MatchScheduleRepository(
        MatchesDbContext dbContext,
        ILogger<MatchScheduleRepository> logger)
    {
        _dbContext = dbContext;
        _logger = logger;
    }

    public Task<bool> HasMatchesAsync(Guid tournamentId, CancellationToken cancellationToken) =>
        _dbContext.Matches.AnyAsync(match => match.TournamentId == tournamentId, cancellationToken);

    public async Task<UnitResult<Error>> AddRangeAsync(IReadOnlyCollection<Match> matches, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(matches);

        try
        {
            await _dbContext.Matches.AddRangeAsync(matches, cancellationToken);
            return UnitResult.Success<Error>();
        }
        catch (InvalidOperationException exception)
        {
            _logger.LogError(exception, "Failed to stage generated matches");
            return Error.Failure("matches.generate.add.failed", "Failed to stage generated matches.").AsCritical();
        }
    }
}
