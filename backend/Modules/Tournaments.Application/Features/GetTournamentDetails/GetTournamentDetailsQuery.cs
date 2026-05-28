using Core.Abstractions;

namespace Tournaments.Application.Features.GetTournamentDetails;

public sealed record GetTournamentDetailsQuery(string Slug) : IQuery;
