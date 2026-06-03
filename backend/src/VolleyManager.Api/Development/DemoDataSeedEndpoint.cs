using CSharpFunctionalExtensions;
using Matches.Domain;
using Matches.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Players.Domain;
using Players.Infrastructure.Persistence;
using SharedKernel;
using TournamentTeams.Domain;
using TournamentTeams.Infrastructure.Persistence;
using Tournaments.Domain;
using Tournaments.Infrastructure.Persistence;

namespace VolleyManager.Api.Development;

public static class DemoDataSeedEndpoint
{
    public static IEndpointRouteBuilder MapDemoDataSeedEndpoint(this IEndpointRouteBuilder endpoints)
    {
        endpoints.MapPost("/dev/seed-demo-data", SeedAsync)
            .WithName("SeedDemoData")
            .WithTags("Development")
            .WithSummary("Seed demo data for local Scalar debugging")
            .WithDescription("Development-only endpoint. Pass reset=true to clear module data before seeding.");

        return endpoints;
    }

    private static async Task<Microsoft.AspNetCore.Http.IResult> SeedAsync(
        bool reset,
        TournamentsDbContext tournamentsDbContext,
        PlayersDbContext playersDbContext,
        TournamentTeamsDbContext tournamentTeamsDbContext,
        MatchesDbContext matchesDbContext,
        TimeProvider timeProvider,
        CancellationToken cancellationToken)
    {
        await MigrateAsync(
            tournamentsDbContext,
            playersDbContext,
            tournamentTeamsDbContext,
            matchesDbContext,
            cancellationToken);

        if (reset)
        {
            await ClearAsync(
                tournamentsDbContext,
                playersDbContext,
                tournamentTeamsDbContext,
                matchesDbContext,
                cancellationToken);
        }

        int existingDemoTournaments = await tournamentsDbContext.Database
            .SqlQueryRaw<int>("SELECT COUNT(*) AS \"Value\" FROM tournaments.tournaments WHERE title = 'Kyiv Open 2026'")
            .SingleAsync(cancellationToken);

        if (existingDemoTournaments > 0)
        {
            return Results.Ok(new
            {
                message = "Demo data already exists. Call /dev/seed-demo-data?reset=true to recreate it.",
                counts = await GetCountsAsync(tournamentsDbContext, playersDbContext, tournamentTeamsDbContext, matchesDbContext, cancellationToken),
            });
        }

        List<Player> players = CreatePlayers(timeProvider);
        await playersDbContext.Players.AddRangeAsync(players, cancellationToken);
        await playersDbContext.SaveChangesAsync(cancellationToken);

        List<Tournament> tournaments = CreateTournaments(timeProvider);
        foreach (Tournament tournament in tournaments.Where(tournament =>
                     !string.Equals(tournament.Title.Value, "Lviv Archive Cup", StringComparison.Ordinal)))
        {
            tournament.OpenRegistration(timeProvider);
        }

        await tournamentsDbContext.Tournaments.AddRangeAsync(tournaments, cancellationToken);
        await tournamentsDbContext.SaveChangesAsync(cancellationToken);

        await SetTournamentStatusesAsync(tournamentsDbContext, cancellationToken);

        List<TournamentTeam> teams = CreateTeams(tournaments, players, timeProvider);
        await tournamentTeamsDbContext.TournamentTeams.AddRangeAsync(teams, cancellationToken);
        await tournamentTeamsDbContext.SaveChangesAsync(cancellationToken);

        await SetTournamentTeamStatusesAsync(tournamentTeamsDbContext, cancellationToken);

        List<TournamentTeamPlayer> roster = CreateRoster(teams, players, timeProvider);
        await tournamentTeamsDbContext.TournamentTeamPlayers.AddRangeAsync(roster, cancellationToken);
        await tournamentTeamsDbContext.SaveChangesAsync(cancellationToken);

        List<Match> matches = CreateMatches(tournaments, teams, timeProvider);
        await matchesDbContext.Matches.AddRangeAsync(matches, cancellationToken);
        await matchesDbContext.SaveChangesAsync(cancellationToken);

        await SetMatchStatusesAsync(matchesDbContext, cancellationToken);

        return Results.Ok(new
        {
            message = "Demo data seeded.",
            counts = await GetCountsAsync(tournamentsDbContext, playersDbContext, tournamentTeamsDbContext, matchesDbContext, cancellationToken),
            scalar = "/scalar/v1",
        });
    }

    private static async Task MigrateAsync(
        TournamentsDbContext tournamentsDbContext,
        PlayersDbContext playersDbContext,
        TournamentTeamsDbContext tournamentTeamsDbContext,
        MatchesDbContext matchesDbContext,
        CancellationToken cancellationToken)
    {
        await tournamentsDbContext.Database.MigrateAsync(cancellationToken);
        await playersDbContext.Database.MigrateAsync(cancellationToken);
        await tournamentTeamsDbContext.Database.MigrateAsync(cancellationToken);
        await matchesDbContext.Database.MigrateAsync(cancellationToken);
    }

    private static async Task ClearAsync(
        TournamentsDbContext tournamentsDbContext,
        PlayersDbContext playersDbContext,
        TournamentTeamsDbContext tournamentTeamsDbContext,
        MatchesDbContext matchesDbContext,
        CancellationToken cancellationToken)
    {
        await matchesDbContext.MatchSets.ExecuteDeleteAsync(cancellationToken);
        await matchesDbContext.Matches.ExecuteDeleteAsync(cancellationToken);
        await tournamentTeamsDbContext.TournamentTeamPlayers.ExecuteDeleteAsync(cancellationToken);
        await tournamentTeamsDbContext.TournamentTeams.ExecuteDeleteAsync(cancellationToken);
        await playersDbContext.Players.ExecuteDeleteAsync(cancellationToken);
        await tournamentsDbContext.Tournaments.ExecuteDeleteAsync(cancellationToken);
    }

    private static List<Player> CreatePlayers(TimeProvider timeProvider)
    {
        return
        [
            CreatePlayer("Олена", "Шевченко", new DateOnly(1998, 3, 14), "Libero", timeProvider),
            CreatePlayer("Марія", "Коваль", new DateOnly(2001, 7, 4), "Setter", timeProvider),
            CreatePlayer("Ірина", "Бондар", new DateOnly(1996, 11, 22), "OutsideHitter", timeProvider),
            CreatePlayer("Катерина", "Мельник", new DateOnly(1999, 1, 8), "MiddleBlocker", timeProvider),
            CreatePlayer("Анна", "Романюк", new DateOnly(2002, 5, 19), "Opposite", timeProvider),
            CreatePlayer("Дмитро", "Петренко", new DateOnly(1995, 9, 2), "Universal", timeProvider),
            CreatePlayer("Андрій", "Ткаченко", new DateOnly(1997, 6, 12), "Setter", timeProvider),
            CreatePlayer("Максим", "Литвин", new DateOnly(2000, 12, 1), "MiddleBlocker", timeProvider),
            CreatePlayer("Сергій", "Гончар", new DateOnly(1994, 4, 27), "OutsideHitter", timeProvider),
            CreatePlayer("Юлія", "Савчук", new DateOnly(2003, 2, 6), null, timeProvider),
            CreatePlayer("Назар", "Поліщук", null, "Libero", timeProvider),
            CreatePlayer("Вікторія", "Демченко", new DateOnly(1998, 10, 30), "Universal", timeProvider),
        ];
    }

    private static List<Tournament> CreateTournaments(TimeProvider timeProvider)
    {
        DateTimeOffset now = timeProvider.GetUtcNow();

        return
        [
            CreateTournament("Kyiv Open 2026", "Відкритий турнір у Києві для аматорських команд.", now.AddDays(28), now.AddDays(30), now.AddDays(14), 16, 11, 2, "MIX", 1200, timeProvider),
            CreateTournament("Dnipro Beach Cup 2026", "Пляжний формат, швидкий календар і вечірні матчі.", now.AddDays(45), now.AddDays(47), now.AddDays(25), 12, 8, 1, "MIX", 900, timeProvider),
            CreateTournament("Lviv Spring Cup", "Жіночий весняний кубок у Львові.", now.AddDays(70), now.AddDays(72), now.AddDays(40), 10, 10, 1, "WOMEN", 700, timeProvider),
            CreateTournament("Odesa League Finals", "Фінальний етап чоловічої ліги.", now.AddDays(7), now.AddDays(9), now.AddDays(2), 8, 11, 2, "MEN", 1500, timeProvider),
            CreateTournament("Lviv Archive Cup", "Демо архівного турніру для перевірки фільтрів.", now.AddDays(100), now.AddDays(102), now.AddDays(80), 6, 10, 1, "MIX", 0, timeProvider),
        ];
    }

    private static List<TournamentTeam> CreateTeams(
        IReadOnlyList<Tournament> tournaments,
        IReadOnlyList<Player> players,
        TimeProvider timeProvider)
    {
        return
        [
            CreateTeam(tournaments[0].Id, "Київські Яструби", players[0].Id, timeProvider),
            CreateTeam(tournaments[0].Id, "Подільський Блок", players[1].Id, timeProvider),
            CreateTeam(tournaments[0].Id, "Лівий Берег", players[2].Id, timeProvider),
            CreateTeam(tournaments[0].Id, "Волей Плюс", players[3].Id, timeProvider),
            CreateTeam(tournaments[1].Id, "Дніпро Хвиля", players[4].Id, timeProvider),
            CreateTeam(tournaments[1].Id, "Піщані Аси", players[5].Id, timeProvider),
            CreateTeam(tournaments[1].Id, "Січ", players[6].Id, timeProvider),
            CreateTeam(tournaments[2].Id, "Львівські Левиці", players[7].Id, timeProvider),
            CreateTeam(tournaments[2].Id, "Галичанка Pro", players[8].Id, timeProvider),
            CreateTeam(tournaments[3].Id, "Одеса Шторм", players[9].Id, timeProvider),
            CreateTeam(tournaments[3].Id, "Чорноморець Volley", players[10].Id, timeProvider),
            CreateTeam(tournaments[4].Id, "Архів Team A", players[11].Id, timeProvider),
        ];
    }

    private static List<TournamentTeamPlayer> CreateRoster(
        IReadOnlyList<TournamentTeam> teams,
        IReadOnlyList<Player> players,
        TimeProvider timeProvider)
    {
        List<TournamentTeamPlayer> roster = [];

        for (int index = 0; index < teams.Count; index++)
        {
            TournamentTeam team = teams[index];
            Player captain = players[index % players.Count];

            roster.Add(CreateRosterPlayer(team.TournamentId, team.Id, captain.Id, true, timeProvider));
        }

        return roster;
    }

    private static List<Match> CreateMatches(
        IReadOnlyList<Tournament> tournaments,
        IReadOnlyList<TournamentTeam> teams,
        TimeProvider timeProvider)
    {
        DateTimeOffset now = timeProvider.GetUtcNow();
        List<TournamentTeam> kyivTeams = teams.Where(team => team.TournamentId == tournaments[0].Id).ToList();
        List<TournamentTeam> dniproTeams = teams.Where(team => team.TournamentId == tournaments[1].Id).ToList();
        List<TournamentTeam> odesaTeams = teams.Where(team => team.TournamentId == tournaments[3].Id).ToList();

        Match completedFirst = CreateMatch(tournaments[0].Id, kyivTeams[0].Id, kyivTeams[1].Id, now.AddDays(-1), "Корт 1", timeProvider);
        completedFirst.ConfirmScore([(1, 25, 21), (2, 25, 18)], timeProvider);

        Match completedSecond = CreateMatch(tournaments[0].Id, kyivTeams[2].Id, kyivTeams[3].Id, now.AddDays(-1).AddHours(2), "Корт 2", timeProvider);
        completedSecond.ConfirmScore([(1, 22, 25), (2, 25, 19), (3, 15, 13)], timeProvider);

        return
        [
            completedFirst,
            completedSecond,
            CreateMatch(tournaments[0].Id, kyivTeams[0].Id, kyivTeams[2].Id, now.AddDays(1), "Корт 1", timeProvider),
            CreateMatch(tournaments[0].Id, kyivTeams[1].Id, kyivTeams[3].Id, now.AddDays(1).AddHours(2), "Корт 2", timeProvider),
            CreateMatch(tournaments[1].Id, dniproTeams[0].Id, dniproTeams[1].Id, now.AddDays(45), "Beach 1", timeProvider),
            CreateMatch(tournaments[1].Id, dniproTeams[1].Id, dniproTeams[2].Id, now.AddDays(46), "Beach 2", timeProvider),
            CreateMatch(tournaments[3].Id, odesaTeams[0].Id, odesaTeams[1].Id, now.AddDays(7), "Арена Одеса", timeProvider),
        ];
    }

    private static Player CreatePlayer(
        string firstName,
        string lastName,
        DateOnly? birthDate,
        string? position,
        TimeProvider timeProvider)
    {
        Result<Player, Error> result = Player.Create(null, firstName, lastName, birthDate, position, gender: "Male", heightCm: null, timeProvider);
        return result.Value;
    }

    private static Tournament CreateTournament(
        string title,
        string description,
        DateTimeOffset startsAt,
        DateTimeOffset endsAt,
        DateTimeOffset registrationDeadline,
        int maxTeams,
        int maxPlayersPerTeam,
        int maxGroupsPerTeam,
        string tournamentType,
        decimal registrationFee,
        TimeProvider timeProvider)
    {
        Result<Tournament, Error> result = Tournament.Create(
            title,
            description,
            startsAt,
            endsAt,
            registrationDeadline,
            maxTeams,
            maxPlayersPerTeam,
            maxGroupsPerTeam,
            tournamentType,
            registrationFee,
            timeProvider);

        return result.Value;
    }

    private static TournamentTeam CreateTeam(
        Guid tournamentId,
        string name,
        Guid captainPlayerId,
        TimeProvider timeProvider)
    {
        Result<TournamentTeam, Error> result = TournamentTeam.Create(tournamentId, name, captainPlayerId, timeProvider);
        return result.Value;
    }

    private static TournamentTeamPlayer CreateRosterPlayer(
        Guid tournamentId,
        Guid tournamentTeamId,
        Guid playerId,
        bool isCaptain,
        TimeProvider timeProvider)
    {
        Result<TournamentTeamPlayer, Error> result = TournamentTeamPlayer.Create(
            tournamentId,
            tournamentTeamId,
            playerId,
            isCaptain,
            timeProvider);

        return result.Value;
    }

    private static Match CreateMatch(
        Guid tournamentId,
        Guid homeTournamentTeamId,
        Guid awayTournamentTeamId,
        DateTimeOffset? scheduledAt,
        string court,
        TimeProvider timeProvider)
    {
        Result<Match, Error> result = Match.Create(
            tournamentId,
            homeTournamentTeamId,
            awayTournamentTeamId,
            scheduledAt,
            court,
            timeProvider);

        return result.Value;
    }

    private static async Task SetTournamentStatusesAsync(
        TournamentsDbContext dbContext,
        CancellationToken cancellationToken)
    {
        await dbContext.Database.ExecuteSqlRawAsync(
            """
            UPDATE tournaments.tournaments
            SET status = 'InProgress'
            WHERE title = 'Odesa League Finals';

            UPDATE tournaments.tournaments
            SET status = 'Archived'
            WHERE title = 'Lviv Archive Cup';
            """,
            cancellationToken);
    }

    private static async Task SetTournamentTeamStatusesAsync(
        TournamentTeamsDbContext dbContext,
        CancellationToken cancellationToken)
    {
        await dbContext.Database.ExecuteSqlRawAsync(
            """
            UPDATE tournament_teams.tournament_teams
            SET status = 'Approved'
            WHERE name IN ('Київські Яструби', 'Подільський Блок', 'Лівий Берег', 'Дніпро Хвиля', 'Одеса Шторм');

            UPDATE tournament_teams.tournament_teams
            SET status = 'Rejected'
            WHERE name = 'Волей Плюс';

            UPDATE tournament_teams.tournament_teams
            SET status = 'Cancelled'
            WHERE name = 'Архів Team A';
            """,
            cancellationToken);
    }

    private static async Task SetMatchStatusesAsync(
        MatchesDbContext dbContext,
        CancellationToken cancellationToken)
    {
        await dbContext.Database.ExecuteSqlRawAsync(
            """
            UPDATE matches.matches
            SET status = 'Postponed'
            WHERE court = 'Beach 2';

            UPDATE matches.matches
            SET status = 'InProgress'
            WHERE court = 'Арена Одеса';
            """,
            cancellationToken);
    }

    private static async Task<object> GetCountsAsync(
        TournamentsDbContext tournamentsDbContext,
        PlayersDbContext playersDbContext,
        TournamentTeamsDbContext tournamentTeamsDbContext,
        MatchesDbContext matchesDbContext,
        CancellationToken cancellationToken)
    {
        return new
        {
            tournaments = await tournamentsDbContext.Tournaments.CountAsync(cancellationToken),
            players = await playersDbContext.Players.CountAsync(cancellationToken),
            teams = await tournamentTeamsDbContext.TournamentTeams.CountAsync(cancellationToken),
            rosterEntries = await tournamentTeamsDbContext.TournamentTeamPlayers.CountAsync(cancellationToken),
            matches = await matchesDbContext.Matches.CountAsync(cancellationToken),
            sets = await matchesDbContext.MatchSets.CountAsync(cancellationToken),
        };
    }
}
