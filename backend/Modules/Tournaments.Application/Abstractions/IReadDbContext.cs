using Tournaments.Domain;

namespace Tournaments.Application.Abstractions;

public interface IReadDbContext
{
    IQueryable<Tournament> TournamentsRead { get; }

}