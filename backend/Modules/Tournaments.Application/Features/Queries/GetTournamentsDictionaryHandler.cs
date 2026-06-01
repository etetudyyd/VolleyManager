using Core.Abstractions;
using Core.Database;
using Dapper;
using SharedKernel;
using Tournaments.Contracts;
using Tournaments.Contracts.Requests;
using Tournaments.Contracts.Responses;
using Tournaments.Domain;

namespace Tournaments.Application.Features.Queries;

public sealed record GetTournamentsDictionaryQuery(GetTournamentsDictionaryRequest Request) : IQuery;

public sealed class GetTournamentsDictionaryHandler
    : IQueryHandler<PaginationResponse<TournamentItemDto>, GetTournamentsDictionaryQuery>
{
    private readonly ITransactionManager<TournamentsModule> _transactionManager;

    public GetTournamentsDictionaryHandler(ITransactionManager<TournamentsModule> transactionManager)
    {
        _transactionManager = transactionManager;
    }

    public async Task<PaginationResponse<TournamentItemDto>> Handle(
        GetTournamentsDictionaryQuery query,
        CancellationToken cancellationToken)
    {
        GetTournamentsDictionaryRequest request = query.Request;
        int page = Math.Max(1, request.Page ?? PaginationConstants.DEFAULT_PAGE);
        int pageSize = NormalizePageSize(request.PageSize);
        int offset = (page - 1) * pageSize;

        DynamicParameters parameters = new();
        parameters.Add("page_size", pageSize);
        parameters.Add("offset", offset);

        string whereClause = string.Empty;
        if (!string.IsNullOrWhiteSpace(request.Search))
        {
            whereClause = "WHERE title ILIKE @search";
            parameters.Add("search", $"%{request.Search}%");
        }

        System.Data.Common.DbConnection connection = _transactionManager.GetDbConnection();

        IEnumerable<TournamentDictionaryItemRow> rows =
            await connection.QueryAsync<TournamentDictionaryItemRow>(
                new CommandDefinition(
                    $"""
                     SELECT
                         id AS Id,
                         title AS Name,
                         starts_at AS StartsAt,
                         CAST(COUNT(*) OVER() AS INT) AS TotalCount
                     FROM {Constants.TOURNAMENT_TABLE_ROUTE}
                     {whereClause}
                     ORDER BY starts_at ASC, title ASC
                     LIMIT @page_size
                     OFFSET @offset;
                     """,
                    parameters,
                    cancellationToken: cancellationToken));

        List<TournamentDictionaryItemRow> rowsList = rows.ToList();
        int totalCount = rowsList.FirstOrDefault()?.TotalCount ?? 0;

        List<TournamentItemDto> items = rowsList
            .Select(row => new TournamentItemDto(
                row.Id,
                row.Name,
                new DateTimeOffset(DateTime.SpecifyKind(row.StartsAt, DateTimeKind.Utc))))
            .ToList();

        return new PaginationResponse<TournamentItemDto>(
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

    private sealed record TournamentDictionaryItemRow(
        Guid Id,
        string Name,
        DateTime StartsAt,
        int TotalCount);
}
