using Core.Abstractions;
using CSharpFunctionalExtensions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using SharedKernel;
using Tournaments.Application.Abstractions;
using Tournaments.Contracts.Responses;
using Tournaments.Domain;
using TournamentSlug = Tournaments.Domain.VOs.TournamentSlug;

namespace Tournaments.Application.Features.Queries;

public sealed record GetTournamentDetailsQuery(string Slug) : IQuery;

public sealed class GetTournamentDetailsHandler
    : IQueryHandlerWithResult<TournamentDetailsResponse, GetTournamentDetailsQuery>
{
    private readonly IReadDbContext _context;
    private readonly ILogger<GetTournamentDetailsHandler> _logger;

    public GetTournamentDetailsHandler(
        IReadDbContext context,
        ILogger<GetTournamentDetailsHandler> logger)
    {
        _context = context;
        _logger = logger;
    }

    public async Task<Result<TournamentDetailsResponse, Error>> Handle(
        GetTournamentDetailsQuery query,
        CancellationToken cancellationToken)
    {
        Result<TournamentSlug, Error> slugResult = TournamentSlug.Create(query.Slug);
        if (slugResult.IsFailure)
        {
            _logger.LogInformation(
                "Tournament details request rejected because slug {TournamentSlug} is invalid",
                query.Slug);

            return slugResult.Error;
        }

        _logger.LogDebug(
            "Loading tournament details by slug {TournamentSlug}",
            slugResult.Value.Value);

        TournamentDetailsResponse? tournament = await _context.TournamentsRead
                .Where(t => t.Slug == slugResult.Value)
                .Select(t => new TournamentDetailsResponse
                {
                    Id = t.Id,
                    Slug = t.Slug.Value,
                    Title = t.Title.Value,
                    Description = t.Description,
                    Status = t.Status.ToString(),
                    StartsAt = t.StartsAt,
                    EndsAt = t.EndsAt,
                    RegistrationDeadline = t.RegistrationDeadline,
                    MaxTeams = t.AmountOfTeamsValid.Value,
                    MaxPlayersPerTeam = t.PlayersPerTeamValid.Value,
                    MaxGroupsPerTeam = t.GroupsPerTeamValid.Value,
                    TournamentType = t.TournamentType.Value,
                    RegistrationFee = t.RegistrationFee.Value,
                })
                .FirstOrDefaultAsync(cancellationToken);

        if (tournament is null)
        {
            _logger.LogInformation(
                "Tournament with slug {TournamentSlug} was not found",
                query.Slug);

            return TournamentErrors.NotFound(query.Slug);
        }

        _logger.LogDebug(
            "Tournament {TournamentId} with slug {TournamentSlug} loaded",
            tournament.Id,
            tournament.Slug);

        return tournament;
    }
}
