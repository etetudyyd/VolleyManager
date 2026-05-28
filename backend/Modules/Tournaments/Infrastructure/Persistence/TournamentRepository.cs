using System.Linq.Expressions;
using CSharpFunctionalExtensions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using SharedKernel;
using Tournaments.Application.Abstractions;
using Tournaments.Domain;
using TournamentSlug = Tournaments.Domain.VOs.TournamentSlug;

namespace Tournaments.Infrastructure.Persistence;

public sealed class TournamentRepository : ITournamentRepository
{
    private readonly TournamentsDbContext _dbContext;
    private readonly ILogger<TournamentRepository> _logger;

    public TournamentRepository(
        TournamentsDbContext dbContext,
        ILogger<TournamentRepository> logger)
    {
        _dbContext = dbContext;
        _logger = logger;
    }

    public Task<bool> SlugExistsAsync(string slug, CancellationToken cancellationToken) =>
        _dbContext.Tournaments.AnyAsync(tournament => tournament.Slug == TournamentSlug.FromDatabase(slug), cancellationToken);

    public async Task<Result<Guid, Error>> AddAsync(Tournament tournament, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(tournament);

        try
        {
            await _dbContext.Tournaments.AddAsync(tournament, cancellationToken);

            _logger.LogDebug(
                "Tournament {TournamentId} with slug {TournamentSlug} staged for persistence",
                tournament.Id,
                tournament.Slug.Value);

            return tournament.Id;
        }
        catch (InvalidOperationException exception)
        {
            _logger.LogError(
                exception,
                "Failed to stage tournament {TournamentId} with slug {TournamentSlug}",
                tournament.Id,
                tournament.Slug.Value);

            return Error.Failure("tournament.add.failed", "Failed to add tournament.").AsCritical();
        }
    }

    public async Task<Result<Tournament, Error>> GetBy(
        Expression<Func<Tournament, bool>> predicate,
        CancellationToken cancellationToken = default)
    {
        Tournament? tournament = await _dbContext.Tournaments.FirstOrDefaultAsync(predicate, cancellationToken);

        return tournament
               ?? (Result<Tournament, Error>)GeneralErrors.NotFound();
    }
}
