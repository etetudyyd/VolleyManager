using System.Linq.Expressions;
using CSharpFunctionalExtensions;
using SharedKernel;
using Tournaments.Domain;

namespace Tournaments.Application.Abstractions;

public interface ITournamentRepository
{
    Task<bool> SlugExistsAsync(string slug, CancellationToken cancellationToken);

    Task<Result<Guid, Error>> AddAsync(Tournament tournament, CancellationToken cancellationToken);

    Task<Result<Tournament, Error>> GetBy(
        Expression<Func<Tournament, bool>> predicate,
        CancellationToken cancellationToken = default);
}
