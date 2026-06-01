using SharedKernel;

namespace Tournaments.Contracts.Requests;

public sealed record GetTournamentsDictionaryRequest
{
    public string? Search { get; init; } = string.Empty;

    public int? Page { get; init; } = PaginationConstants.DEFAULT_PAGE;

    public int? PageSize { get; init; } = PaginationConstants.DEFAULT_PAGE_SIZE;
}
