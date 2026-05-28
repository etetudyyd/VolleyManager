using Core.Abstractions;

namespace Players.Application.Features.GetPlayerDetails;

public sealed record GetPlayerDetailsQuery(Guid Id) : IQuery;
