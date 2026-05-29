using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;
using CSharpFunctionalExtensions;
using SharedKernel;

namespace Tournaments.Domain.VOs;

public readonly partial record struct TournamentSlug
{
    public const int MAX_LENGTH = 180;

    private TournamentSlug(string value)
    {
        Value = value;
    }

    public string Value { get; }

    public static Result<TournamentSlug, Error> Create(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return Error.Validation("tournament.slug.required", "Tournament slug is required.", "slug");
        }

        string slug = Normalize(value);

        if (slug.Length > MAX_LENGTH)
        {
            return Error.Validation("tournament.slug.tooLong", $"Tournament slug must be {MAX_LENGTH} characters or fewer.", "slug");
        }

        return new TournamentSlug(slug);
    }

    public static Result<TournamentSlug, Error> FromTitle(TournamentTitle title)
    {
        string slug = Normalize(title.Value);

        return string.IsNullOrWhiteSpace(slug)
            ? Error.Validation("tournament.slug.invalid", "Tournament slug cannot be generated from title.", "slug")
            : new TournamentSlug(slug);
    }

    public static TournamentSlug FromTournamentDate(DateTimeOffset startsAt) =>
        new(startsAt.ToUniversalTime().ToString("dd-MM-yyyy", CultureInfo.InvariantCulture));

    public static TournamentSlug FromDatabase(string value) => new(value);

    public override string ToString() => Value;

    private static string Normalize(string value)
    {
        string normalized = value.Normalize(NormalizationForm.FormD);
        var builder = new StringBuilder(normalized.Length);

        foreach (char character in normalized)
        {
            UnicodeCategory category = CharUnicodeInfo.GetUnicodeCategory(character);

            if (category != UnicodeCategory.NonSpacingMark)
            {
                builder.Append(character);
            }
        }

        string withoutDiacritics = builder
            .ToString()
            .Normalize(NormalizationForm.FormC)
            .ToLowerInvariant();

        string slug = InvalidSlugCharactersRegex().Replace(withoutDiacritics, "-");

        return RepeatedHyphenRegex().Replace(slug, "-").Trim('-');
    }

    [GeneratedRegex("[^a-z0-9]+", RegexOptions.CultureInvariant)]
    private static partial Regex InvalidSlugCharactersRegex();

    [GeneratedRegex("-+", RegexOptions.CultureInvariant)]
    private static partial Regex RepeatedHyphenRegex();
}
