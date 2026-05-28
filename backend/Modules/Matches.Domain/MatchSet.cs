namespace Matches.Domain;

public sealed class MatchSet
{
    private MatchSet()
    {
    }

    private MatchSet(Guid id, Guid matchId, int setNumber, int homePoints, int awayPoints)
    {
        Id = id;
        MatchId = matchId;
        SetNumber = setNumber;
        HomePoints = homePoints;
        AwayPoints = awayPoints;
    }

    public Guid Id { get; private set; }
    public Guid MatchId { get; private set; }
    public int SetNumber { get; private set; }
    public int HomePoints { get; private set; }
    public int AwayPoints { get; private set; }

    public static MatchSet Create(Guid matchId, int setNumber, int homePoints, int awayPoints) =>
        new(Guid.CreateVersion7(), matchId, setNumber, homePoints, awayPoints);
}
