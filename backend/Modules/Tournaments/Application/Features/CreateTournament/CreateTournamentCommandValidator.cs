using Core.Validation;
using FluentValidation;
using Tournaments.Domain;
using Tournaments.Domain.VOs;

namespace Tournaments.Application.Features.CreateTournament;

public sealed class CreateTournamentCommandValidator : AbstractValidator<CreateTournamentCommand>
{
    public CreateTournamentCommandValidator()
    {
        RuleFor(command => command.Title)
            .MustBeValueObject(TournamentTitle.Create);

        RuleFor(command => command.StartsAt)
            .LessThan(command => command.EndsAt)
            .WithError(TournamentErrors.DatesAreInvalid);

        RuleFor(command => command.RegistrationDeadline)
            .LessThan(command => command.StartsAt)
            .WithError(TournamentErrors.RegistrationDeadlineIsInvalid);

        RuleFor(command => command.TimeZone)
            .MustBeValueObject(TournamentTimeZone.Create);

        RuleFor(command => command.MaxTeams)
            .MustBeValueObject(TournamentTeamLimit.Create);

        RuleFor(command => command.MaxPlayersPerTeam)
            .MustBeValueObject(TournamentRosterLimit.Create);

        RuleFor(command => command.RegistrationFee)
            .MustBeValueObject(RegistrationFee.Create);

        RuleFor(command => command.Currency)
            .MustBeValueObject(Currency.Create);
    }
}
