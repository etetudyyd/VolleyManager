using Core.Abstractions;
using CSharpFunctionalExtensions;
using Microsoft.EntityFrameworkCore;
using Players.Application.Abstractions;
using Players.Contracts.Responses;
using Players.Domain;
using SharedKernel;

namespace Players.Application.Features.Queries;

public sealed record GetPlayerDetailsQuery(Guid Id) : IQuery;

public sealed class GetPlayerDetailsHandler : IQueryHandlerWithResult<PlayerResponse, GetPlayerDetailsQuery>
{
    private readonly IPlayersReadDbContext _context;

    public GetPlayerDetailsHandler(IPlayersReadDbContext context)
    {
        _context = context;
    }

    public async Task<Result<PlayerResponse, Error>> Handle(
        GetPlayerDetailsQuery query,
        CancellationToken cancellationToken = default)
    {
        PlayerResponse? player = await _context.PlayersRead
            .Where(player => player.Id == query.Id)
            .Select(player => new PlayerResponse(
                player.Id,
                player.UserId,
                player.FirstName,
                player.LastName,
                player.BirthDate,
                player.Position == null ? null : player.Position.ToString(),
                player.Gender == null ? null : player.Gender.ToString(),
                player.HeightCm))
            .FirstOrDefaultAsync(cancellationToken);

        return player is null ? PlayerErrors.NotFound(query.Id) : player;
    }
}
