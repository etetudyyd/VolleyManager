using SharedKernel;

namespace Tournaments.Contracts.Requests;

public sealed record GetTournamentsRequest
{
    public string? Search { get; init; } = string.Empty;

    public string? Status { get; init; } = string.Empty;

    public int? Page { get; init; } = PaginationConstants.DEFAULT_PAGE;

    public int? PageSize { get; init; } = PaginationConstants.DEFAULT_PAGE_SIZE;

    public string SortBy { get; init; } = string.Empty;

    public string SortDirection { get; init; } = "asc";
}
