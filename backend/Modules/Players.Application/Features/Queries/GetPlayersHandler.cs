using Core.Abstractions;
using Microsoft.EntityFrameworkCore;
using Players.Application.Abstractions;
using Players.Contracts.Requests;
using Players.Contracts.Responses;
using Players.Domain;
using SharedKernel;

namespace Players.Application.Features.Queries;

public sealed record GetPlayersQuery(GetPlayersRequest Request) : IQuery;

public sealed class GetPlayersHandler : IQueryHandler<PaginationResponse<PlayerResponse>, GetPlayersQuery>
{
    private readonly IPlayersReadDbContext _context;

    public GetPlayersHandler(IPlayersReadDbContext context)
    {
        _context = context;
    }

    public async Task<PaginationResponse<PlayerResponse>> Handle(
        GetPlayersQuery query,
        CancellationToken cancellationToken = default)
    {
        GetPlayersRequest request = query.Request;
        int page = Math.Max(1, request.Page ?? PaginationConstants.DEFAULT_PAGE);
        int pageSize = NormalizePageSize(request.PageSize);
        IQueryable<Player> playersQuery = _context.PlayersRead;

        if (!string.IsNullOrWhiteSpace(request.Search))
        {
            string search = $"%{request.Search}%";
            playersQuery = playersQuery.Where(player =>
                EF.Functions.Like(player.FirstName, search)
                || EF.Functions.Like(player.LastName, search));
        }

        if (!string.IsNullOrWhiteSpace(request.Position)
            && Enum.TryParse(request.Position.Trim(), ignoreCase: true, out PlayerPosition position))
        {
            playersQuery = playersQuery.Where(player => player.Position == position);
        }

        int totalCount = await playersQuery.CountAsync(cancellationToken);

        playersQuery = ApplySorting(playersQuery, request.SortBy, request.SortDirection);

        List<PlayerResponse> items = await playersQuery
            .Select(player => new PlayerResponse(
                player.Id,
                player.UserId,
                player.FirstName,
                player.LastName,
                player.BirthDate,
                player.Position == null ? null : player.Position.ToString(),
                player.Gender == null ? null : player.Gender.ToString(),
                player.HeightCm))
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(cancellationToken);

        return new PaginationResponse<PlayerResponse>(
            items,
            totalCount,
            page,
            pageSize);
    }

    private static IQueryable<Player> ApplySorting(
        IQueryable<Player> query,
        string sortBy,
        string sortDirection)
    {
        bool isDescending = sortDirection.Equals("desc", StringComparison.OrdinalIgnoreCase);

        return sortBy.ToLowerInvariant() switch
        {
            "firstname" => isDescending
                ? query.OrderByDescending(player => player.FirstName).ThenByDescending(player => player.LastName)
                : query.OrderBy(player => player.FirstName).ThenBy(player => player.LastName),
            "createdat" => isDescending
                ? query.OrderByDescending(player => player.CreatedAt)
                : query.OrderBy(player => player.CreatedAt),
            _ => isDescending
                ? query.OrderByDescending(player => player.LastName).ThenByDescending(player => player.FirstName)
                : query.OrderBy(player => player.LastName).ThenBy(player => player.FirstName),
        };
    }

    private static int NormalizePageSize(int? pageSize)
    {
        int value = pageSize ?? PaginationConstants.DEFAULT_PAGE_SIZE;
        return value <= 0 ? PaginationConstants.DEFAULT_PAGE_SIZE : Math.Min(value, PaginationConstants.MAX_PAGE_SIZE);
    }
}
