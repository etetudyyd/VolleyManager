using SharedKernel;

namespace TournamentTeams.Contracts.Requests;

public sealed record GetTournamentTeamsRequest
{
    public Guid? TournamentId { get; init; }

    public string? Search { get; init; } = string.Empty;

    public string? Status { get; init; } = string.Empty;

    public int? Page { get; init; } = PaginationConstants.DEFAULT_PAGE;

    public int? PageSize { get; init; } = PaginationConstants.DEFAULT_PAGE_SIZE;

    public string SortBy { get; init; } = string.Empty;

    public string SortDirection { get; init; } = "asc";
}
