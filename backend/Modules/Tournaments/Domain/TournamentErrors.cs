using SharedKernel;

namespace Tournaments.Domain;

public static class TournamentErrors
{
    public static Error TitleIsRequired =>
        Error.Validation("tournament.title.required", "Tournament title is required.", "title");

    public static Error DatesAreInvalid =>
        Error.Validation("tournament.dates.invalid", "Tournament start date must be earlier than end date.");

    public static Error RegistrationDeadlineIsInvalid =>
        Error.Validation("tournament.registrationDeadline.invalid", "Registration deadline must be earlier than tournament start date.", "registrationDeadline");

    public static Error TeamLimitsAreInvalid =>
        Error.Validation("tournament.teamLimits.invalid", "Tournament team and roster limits must be positive.");

    public static Error CurrencyIsRequired =>
        Error.Validation("tournament.currency.required", "Currency is required.", "currency");

    public static Error NotFound(string slug) =>
        Error.NotFound("tournament.notFound", $"Tournament with slug '{slug}' was not found.", "slug");

    public static Error SlugConflict(string slug) =>
        Error.Conflict("tournament.slug.conflict", $"Tournament slug '{slug}' is already used.", "slug");
}
