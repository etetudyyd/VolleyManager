using Core.Abstractions;
using Microsoft.EntityFrameworkCore;
using Players.Application.Abstractions;
using Players.Contracts.Responses;

namespace Players.Application.Features.GetPlayers;

public sealed class GetPlayersHandler : IQueryHandler<GetPlayersResponse, GetPlayersQuery>
{
    private readonly IPlayersReadDbContext _context;

    public GetPlayersHandler(IPlayersReadDbContext context)
    {
        _context = context;
    }

    public async Task<GetPlayersResponse> Handle(GetPlayersQuery query, CancellationToken cancellationToken = default)
    {
        PlayerResponse[] items = await _context.PlayersRead
            .OrderBy(player => player.LastName)
            .ThenBy(player => player.FirstName)
            .Select(player => new PlayerResponse(player.Id, player.UserId, player.FirstName, player.LastName, player.BirthDate, player.Position == null ? null : player.Position.ToString()))
            .Take(100)
            .ToArrayAsync(cancellationToken);

        return new GetPlayersResponse(items);
    }
}
