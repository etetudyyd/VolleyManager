using Core.Abstractions;
using Core.Database;
using Dapper;
using Tournaments.Contracts;
using Tournaments.Contracts.Responses;
using Tournaments.Domain;

namespace Tournaments.Application.Features.GetTournaments;

public sealed class GetTournamentsHandler
    : IQueryHandler<GetTournamentsResponse, GetTournamentsQuery>
{
    private readonly ITransactionManager<TournamentsModule> _transactionManager;

    public GetTournamentsHandler(ITransactionManager<TournamentsModule> transactionManager)
    {
        _transactionManager = transactionManager;
    }

    public async Task<GetTournamentsResponse> Handle(
        GetTournamentsQuery query,
        CancellationToken cancellationToken)
    {
        const string sql = $"""
                            SELECT
                                id AS Id,
                                slug AS Slug,
                                title AS Title,
                                status AS Status,
                                starts_at AS StartsAt,
                                ends_at AS EndsAt,
                                max_teams AS MaxTeams
                            FROM {Constants.TOURNAMENT_TABLE_ROUTE}
                            ORDER BY starts_at DESC
                            LIMIT 50;
                            """;

        System.Data.Common.DbConnection connection = _transactionManager.GetDbConnection();
        IEnumerable<TournamentListItemRow> rows =
            await connection.QueryAsync<TournamentListItemRow>(new CommandDefinition(sql, cancellationToken: cancellationToken));

        TournamentListItemResponse[] items = rows
            .Select(row => new TournamentListItemResponse(
                row.Id,
                row.Slug,
                row.Title,
                row.Status,
                new DateTimeOffset(DateTime.SpecifyKind(row.StartsAt, DateTimeKind.Utc)),
                new DateTimeOffset(DateTime.SpecifyKind(row.EndsAt, DateTimeKind.Utc)),
                row.MaxTeams))
            .ToArray();

        return new GetTournamentsResponse(items);
    }

    private sealed record TournamentListItemRow(
        Guid Id,
        string Slug,
        string Title,
        string Status,
        DateTime StartsAt,
        DateTime EndsAt,
        int MaxTeams);
}
