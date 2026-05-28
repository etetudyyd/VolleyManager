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
    private readonly ITransactionManager _transactionManager;

    public GetTournamentsHandler(ITransactionManager transactionManager)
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
        IEnumerable<TournamentListItemResponse> items =
            await connection.QueryAsync<TournamentListItemResponse>(new CommandDefinition(sql, cancellationToken: cancellationToken));

        return new GetTournamentsResponse(items.ToArray());
    }
}
