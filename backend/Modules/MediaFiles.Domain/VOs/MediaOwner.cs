using CSharpFunctionalExtensions;
using SharedKernel;

namespace MediaFiles.Domain.VOs;

public sealed record MediaOwner
{
    private static readonly HashSet<string> AllowedContext =
    [
        "department",
        "location",
        "position",
        "user",
        "tournament"
    ];

    public string Context { get; }

    public Guid EntityId { get; }

    private MediaOwner(string context, Guid entityId)
    {
        Context = context;
        EntityId = entityId;
    }

    public static Result<MediaOwner, Error> Create(string context, Guid entityId)
    {
        if (string.IsNullOrWhiteSpace(context) || context.Length > 50)
            return GeneralErrors.ValueIsInvalid(nameof(context));

        string normalizedContext = context.Trim().ToLowerInvariant();
        if (!AllowedContext.Contains(normalizedContext))
            return GeneralErrors.ValueIsInvalid(nameof(context));

        if (entityId == Guid.Empty)
            return GeneralErrors.ValueIsInvalid(nameof(entityId));

        return new MediaOwner(normalizedContext, entityId);
    }

    public static Result<MediaOwner, Error> ForDepartment(Guid departmentId) => Create("department", departmentId);

    public static Result<MediaOwner, Error> ForLocation(Guid locationId) => Create("location", locationId);

    public static Result<MediaOwner, Error> ForPosition(Guid positionId) => Create("position", positionId);

    public static Result<MediaOwner, Error> ForUser(Guid userId) => Create("user", userId);

    public static Result<MediaOwner, Error> ForTournament(Guid tournamentId) => Create("tournament", tournamentId);
}
