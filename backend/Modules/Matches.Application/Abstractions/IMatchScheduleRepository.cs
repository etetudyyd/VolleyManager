using CSharpFunctionalExtensions;
using Matches.Domain;
using SharedKernel;

namespace Matches.Application.Abstractions;

public interface IMatchScheduleRepository
{
    Task<bool> HasMatchesAsync(Guid tournamentId, CancellationToken cancellationToken);

    Task<UnitResult<Error>> AddRangeAsync(IReadOnlyCollection<Match> matches, CancellationToken cancellationToken);
}
