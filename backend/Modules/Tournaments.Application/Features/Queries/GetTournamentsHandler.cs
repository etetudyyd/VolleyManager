using Core.Abstractions;
using Core.Database;
using Dapper;
using Tournaments.Contracts;
using Tournaments.Contracts.Requests;
using Tournaments.Contracts.Responses;
using Tournaments.Domain;
using SharedKernel;

namespace Tournaments.Application.Features.Queries;

public sealed record GetTournamentsQuery(GetTournamentsRequest Request) : IQuery;

public sealed class GetTournamentsHandler
    : IQueryHandler<PaginationResponse<TournamentListItemResponse>, GetTournamentsQuery>
{
    private readonly ITransactionManager<TournamentsModule> _transactionManager;

    public GetTournamentsHandler(ITransactionManager<TournamentsModule> transactionManager)
    {
        _transactionManager = transactionManager;
    }

    public async Task<PaginationResponse<TournamentListItemResponse>> Handle(
        GetTournamentsQuery query,
        CancellationToken cancellationToken)
    {
        GetTournamentsRequest request = query.Request;
        int page = Math.Max(1, request.Page ?? PaginationConstants.DEFAULT_PAGE);
        int pageSize = NormalizePageSize(request.PageSize);
        int offset = (page - 1) * pageSize;

        DynamicParameters parameters = new();
        parameters.Add("page_size", pageSize);
        parameters.Add("offset", offset);

        List<string> conditions = [];

        if (!string.IsNullOrWhiteSpace(request.Search))
        {
            conditions.Add("""
                           (
                               title ILIKE @search
                               OR slug ILIKE @search
                           )
                           """);
            parameters.Add("search", $"%{request.Search}%");
        }

        if (!string.IsNullOrWhiteSpace(request.Status))
        {
            conditions.Add("status = @status");
            parameters.Add("status", request.Status);
        }

        string whereClause = conditions.Count > 0
            ? "WHERE " + string.Join(" AND ", conditions)
            : string.Empty;

        string orderBy = request.SortBy.ToLowerInvariant() switch
        {
            "title" => "title",
            "status" => "status",
            "endsat" => "ends_at",
            _ => "starts_at",
        };

        string sortDirection = request.SortDirection.Equals("desc", StringComparison.OrdinalIgnoreCase)
            ? "DESC"
            : "ASC";

        System.Data.Common.DbConnection connection = _transactionManager.GetDbConnection();

        IEnumerable<TournamentListItemRow> rows =
            await connection.QueryAsync<TournamentListItemRow>(
                new CommandDefinition(
                    $"""
                     SELECT
                         id AS Id,
                         slug AS Slug,
                         title AS Title,
                         status AS Status,
                         starts_at AS StartsAt,
                         ends_at AS EndsAt,
                         max_teams AS MaxTeams,
                         CAST(COUNT(*) OVER() AS INT) AS TotalCount
                     FROM {Constants.TOURNAMENT_TABLE_ROUTE}
                     {whereClause}
                     ORDER BY {orderBy} {sortDirection}
                     LIMIT @page_size
                     OFFSET @offset;
                     """,
                    parameters,
                    cancellationToken: cancellationToken));

        List<TournamentListItemRow> rowsList = rows.ToList();
        int totalCount = rowsList.FirstOrDefault()?.TotalCount ?? 0;

        List<TournamentListItemResponse> items = rowsList
            .Select(row => new TournamentListItemResponse(
                row.Id,
                row.Slug,
                row.Title,
                row.Status,
                new DateTimeOffset(DateTime.SpecifyKind(row.StartsAt, DateTimeKind.Utc)),
                new DateTimeOffset(DateTime.SpecifyKind(row.EndsAt, DateTimeKind.Utc)),
                row.MaxTeams))
            .ToList();

        return new PaginationResponse<TournamentListItemResponse>(
            items,
            totalCount,
            page,
            pageSize);
    }

    private static int NormalizePageSize(int? pageSize)
    {
        int value = pageSize ?? PaginationConstants.DEFAULT_PAGE_SIZE;
        return value <= 0 ? PaginationConstants.DEFAULT_PAGE_SIZE : Math.Min(value, PaginationConstants.MAX_PAGE_SIZE);
    }

    private sealed record TournamentListItemRow(
        Guid Id,
        string Slug,
        string Title,
        string Status,
        DateTime StartsAt,
        DateTime EndsAt,
        int MaxTeams,
        int TotalCount);
}
