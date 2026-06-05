using Auth.Infrastructure.Persistence;
using Auth.Infrastructure.Security;
using CSharpFunctionalExtensions;
using Matches.Domain;
using Matches.Infrastructure.Persistence;
using Microsoft.AspNetCore.Identity;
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
            .AllowAnonymous()
            .WithName("SeedDemoData")
            .WithTags("Development")
            .WithSummary("Seed demo data for local Scalar debugging")
            .WithDescription("Development-only endpoint. Pass reset=true to clear module data before seeding.");

        return endpoints;
    }

    private static async Task<Microsoft.AspNetCore.Http.IResult> SeedAsync(
        bool reset,
        AuthDbContext authDbContext,
        UserManager<ApplicationUser> userManager,
        TournamentsDbContext tournamentsDbContext,
        PlayersDbContext playersDbContext,
        TournamentTeamsDbContext tournamentTeamsDbContext,
        MatchesDbContext matchesDbContext,
        TimeProvider timeProvider,
        CancellationToken cancellationToken)
    {
        await MigrateAsync(
            authDbContext,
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

        List<ApplicationUser> users = await CreateDemoUsersAsync(userManager, timeProvider, cancellationToken);
        List<Player> players = CreatePlayers(users, timeProvider);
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
        AuthDbContext authDbContext,
        TournamentsDbContext tournamentsDbContext,
        PlayersDbContext playersDbContext,
        TournamentTeamsDbContext tournamentTeamsDbContext,
        MatchesDbContext matchesDbContext,
        CancellationToken cancellationToken)
    {
        await authDbContext.Database.MigrateAsync(cancellationToken);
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

    private static async Task<List<ApplicationUser>> CreateDemoUsersAsync(
        UserManager<ApplicationUser> userManager,
        TimeProvider timeProvider,
        CancellationToken cancellationToken)
    {
        List<ApplicationUser> users = [];

        foreach (DemoPlayerSeed seed in GetDemoPlayerSeeds())
        {
            cancellationToken.ThrowIfCancellationRequested();

            ApplicationUser? user = await userManager.FindByEmailAsync(seed.Email);
            if (user is null)
            {
                DateTimeOffset now = timeProvider.GetUtcNow();
                user = new ApplicationUser
                {
                    Id = Guid.CreateVersion7(),
                    UserName = seed.Email,
                    Email = seed.Email,
                    EmailConfirmed = true,
                    FirstName = seed.FirstName,
                    LastName = seed.LastName,
                    CreatedAt = now,
                    UpdatedAt = now,
                };

                IdentityResult result = await userManager.CreateAsync(user, "DemoPass123!");
                if (!result.Succeeded)
                {
                    ThrowSeedError($"create demo user {seed.Email}", result);
                }
            }

            users.Add(user);
        }

        return users;
    }

    private static List<Player> CreatePlayers(IReadOnlyList<ApplicationUser> users, TimeProvider timeProvider)
    {
        DemoPlayerSeed[] seeds = GetDemoPlayerSeeds();
        List<Player> players = [];

        for (int index = 0; index < seeds.Length; index++)
        {
            DemoPlayerSeed seed = seeds[index];
            players.Add(CreatePlayer(
                users[index].Id,
                seed.FirstName,
                seed.LastName,
                seed.BirthDate,
                seed.Position,
                seed.Gender,
                seed.HeightCm,
                timeProvider));
        }

        return players;
    }

    private static DemoPlayerSeed[] GetDemoPlayerSeeds() =>
    [
        new("demo.player01@volleymanager.local", "Olena", "Shevchenko", new DateOnly(1998, 3, 14), "Libero", "Female", 170),
        new("demo.player02@volleymanager.local", "Mariya", "Koval", new DateOnly(2001, 7, 4), "Setter", "Female", 174),
        new("demo.player03@volleymanager.local", "Iryna", "Bondar", new DateOnly(1996, 11, 22), "OutsideHitter", "Female", 181),
        new("demo.player04@volleymanager.local", "Kateryna", "Melnyk", new DateOnly(1999, 1, 8), "MiddleBlocker", "Female", 186),
        new("demo.player05@volleymanager.local", "Anna", "Romaniuk", new DateOnly(2002, 5, 19), "Opposite", "Female", 179),
        new("demo.player06@volleymanager.local", "Dmytro", "Petrenko", new DateOnly(1995, 9, 2), "Universal", "Male", 190),
        new("demo.player07@volleymanager.local", "Andriy", "Tkachenko", new DateOnly(1997, 6, 12), "Setter", "Male", 184),
        new("demo.player08@volleymanager.local", "Maksym", "Lytvyn", new DateOnly(2000, 12, 1), "MiddleBlocker", "Male", 197),
        new("demo.player09@volleymanager.local", "Serhiy", "Honchar", new DateOnly(1994, 4, 27), "OutsideHitter", "Male", 188),
        new("demo.player10@volleymanager.local", "Yuliya", "Savchuk", new DateOnly(2003, 2, 6), "Libero", "Female", 168),
        new("demo.player11@volleymanager.local", "Nazar", "Polishchuk", new DateOnly(1998, 8, 16), "Opposite", "Male", 192),
        new("demo.player12@volleymanager.local", "Viktoriya", "Demchenko", new DateOnly(1998, 10, 30), "Universal", "Female", 176),
        new("demo.player13@volleymanager.local", "Bohdan", "Kravets", new DateOnly(1996, 1, 20), "Setter", "Male", 185),
        new("demo.player14@volleymanager.local", "Roman", "Moroz", new DateOnly(1993, 6, 9), "OutsideHitter", "Male", 191),
        new("demo.player15@volleymanager.local", "Taras", "Klymenko", new DateOnly(2001, 4, 11), "MiddleBlocker", "Male", 199),
        new("demo.player16@volleymanager.local", "Sofia", "Marchenko", new DateOnly(2000, 9, 25), "Setter", "Female", 173),
        new("demo.player17@volleymanager.local", "Alina", "Pavlenko", new DateOnly(1997, 12, 5), "OutsideHitter", "Female", 180),
        new("demo.player18@volleymanager.local", "Oksana", "Rudenko", new DateOnly(1999, 8, 13), "MiddleBlocker", "Female", 187),
        new("demo.player19@volleymanager.local", "Artem", "Mazur", new DateOnly(1995, 2, 17), "Libero", "Male", 178),
        new("demo.player20@volleymanager.local", "Yaroslav", "Kozak", new DateOnly(2002, 10, 2), "Universal", "Male", 189),
        new("demo.player21@volleymanager.local", "Denys", "Sydorenko", new DateOnly(1998, 5, 7), "Opposite", "Male", 194),
        new("demo.player22@volleymanager.local", "Mykola", "Levchenko", new DateOnly(1996, 7, 21), "Setter", "Male", 183),
        new("demo.player23@volleymanager.local", "Oleksandr", "Bilyk", new DateOnly(1994, 11, 1), "OutsideHitter", "Male", 190),
        new("demo.player24@volleymanager.local", "Vladyslav", "Sokolov", new DateOnly(2000, 3, 18), "MiddleBlocker", "Male", 198),
        new("demo.player25@volleymanager.local", "Natalia", "Hrytsenko", new DateOnly(1999, 6, 28), "Libero", "Female", 169),
        new("demo.player26@volleymanager.local", "Diana", "Chernenko", new DateOnly(2001, 9, 14), "Setter", "Female", 172),
        new("demo.player27@volleymanager.local", "Liliya", "Taran", new DateOnly(1997, 4, 3), "OutsideHitter", "Female", 181),
        new("demo.player28@volleymanager.local", "Veronika", "Kushnir", new DateOnly(2002, 12, 12), "Opposite", "Female", 178),
        new("demo.player29@volleymanager.local", "Ihor", "Fedorenko", new DateOnly(1993, 1, 31), "Universal", "Male", 187),
        new("demo.player30@volleymanager.local", "Pavlo", "Miroshnyk", new DateOnly(1996, 10, 19), "MiddleBlocker", "Male", 201),
        new("demo.player31@volleymanager.local", "Ruslan", "Doroshenko", new DateOnly(1998, 2, 8), "Libero", "Male", 177),
        new("demo.player32@volleymanager.local", "Marta", "Lysenko", new DateOnly(2000, 5, 24), "Setter", "Female", 171),
        new("demo.player33@volleymanager.local", "Anastasiya", "Zakharchenko", new DateOnly(1999, 7, 30), "OutsideHitter", "Female", 182),
        new("demo.player34@volleymanager.local", "Tetiana", "Oliynyk", new DateOnly(1995, 3, 9), "MiddleBlocker", "Female", 188),
        new("demo.player35@volleymanager.local", "Vasyl", "Ponomarenko", new DateOnly(1997, 8, 4), "Opposite", "Male", 193),
        new("demo.player36@volleymanager.local", "Illia", "Zinchenko", new DateOnly(2002, 6, 16), "Universal", "Male", 186),
        new("demo.player37@volleymanager.local", "Hanna", "Horobets", new DateOnly(2001, 1, 23), "Libero", "Female", 167),
        new("demo.player38@volleymanager.local", "Polina", "Vasylenko", new DateOnly(1998, 9, 27), "Setter", "Female", 175),
        new("demo.player39@volleymanager.local", "Valentyn", "Cherniak", new DateOnly(1994, 12, 6), "OutsideHitter", "Male", 189),
        new("demo.player40@volleymanager.local", "Kyrylo", "Havryliuk", new DateOnly(1999, 11, 15), "MiddleBlocker", "Male", 200),
        new("demo.player41@volleymanager.local", "Stepan", "Boyko", new DateOnly(1996, 4, 26), "Opposite", "Male", 195),
        new("demo.player42@volleymanager.local", "Luka", "Melnychenko", new DateOnly(2003, 3, 5), "Universal", "Male", 188),
        new("demo.player43@volleymanager.local", "Nina", "Semenyuk", new DateOnly(1997, 10, 10), "Libero", "Female", 166),
        new("demo.player44@volleymanager.local", "Eva", "Kravchuk", new DateOnly(2002, 2, 22), "Setter", "Female", 174),
        new("demo.player45@volleymanager.local", "Vira", "Zubko", new DateOnly(1998, 6, 1), "OutsideHitter", "Female", 180),
        new("demo.player46@volleymanager.local", "Marko", "Rybak", new DateOnly(1995, 7, 17), "MiddleBlocker", "Male", 202),
        new("demo.player47@volleymanager.local", "Oleh", "Shevtsov", new DateOnly(1993, 9, 29), "Opposite", "Male", 196),
        new("demo.player48@volleymanager.local", "Yevhen", "Bondarenko", new DateOnly(2000, 8, 8), "Universal", "Male", 187),
    ];

    private static List<Tournament> CreateTournaments(TimeProvider timeProvider)
    {
        DateTimeOffset now = timeProvider.GetUtcNow();

        return
        [
            CreateTournament("Kyiv Open 2026", "Відкритий турнір у Києві для аматорських команд.", now.AddDays(28), now.AddDays(30), now.AddDays(14), 16, 11, 2, "MIX", 1200, timeProvider),
            CreateTournament("Dnipro Beach Cup 2026", "Пляжний формат, швидкий календар і вечірні матчі.", now.AddDays(45), now.AddDays(47), now.AddDays(25), 12, 8, 1, "MIX", 900, timeProvider),
            CreateTournament("Lviv Spring Cup", "Жіночий весняний кубок у Львові.", now.AddDays(70), now.AddDays(72), now.AddDays(40), 10, 10, 1, "WOMEN", 700, timeProvider),
            CreateTournament("Odesa League Finals", "Фінальний етап чоловічої ліги.", now.AddDays(7), now.AddDays(9), now.AddDays(2), 8, 11, 2, "MEN", 1500, timeProvider),
            CreateTournament("Schedule Generator Test 2026", "Турнір без матчів для ручної перевірки генерації розкладу.", now.AddDays(21), now.AddDays(23), now.AddDays(10), 16, 10, 4, "MIX", 0, timeProvider),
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
            CreateTeam(tournaments[4].Id, "Generator Team A", players[12].Id, timeProvider),
            CreateTeam(tournaments[4].Id, "Generator Team B", players[13].Id, timeProvider),
            CreateTeam(tournaments[4].Id, "Generator Team C", players[14].Id, timeProvider),
            CreateTeam(tournaments[4].Id, "Generator Team D", players[15].Id, timeProvider),
            CreateTeam(tournaments[4].Id, "Generator Team E", players[16].Id, timeProvider),
            CreateTeam(tournaments[4].Id, "Generator Team F", players[17].Id, timeProvider),
            CreateTeam(tournaments[4].Id, "Generator Team G", players[18].Id, timeProvider),
            CreateTeam(tournaments[4].Id, "Generator Team H", players[19].Id, timeProvider),
            CreateTeam(tournaments[5].Id, "Архів Team A", players[20].Id, timeProvider),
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
            int teamRosterOffset = index * 5 % players.Count;
            HashSet<Guid> teamPlayerIds = [];

            for (int playerIndex = 0; playerIndex < 5; playerIndex++)
            {
                Player player = players[(teamRosterOffset + playerIndex) % players.Count];

                if (teamPlayerIds.Add(player.Id))
                {
                    roster.Add(CreateRosterPlayer(
                        team.TournamentId,
                        team.Id,
                        player.Id,
                        isCaptain: playerIndex == 0,
                        timeProvider));
                }
            }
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
        Guid userId,
        string firstName,
        string lastName,
        DateOnly? birthDate,
        string? position,
        string gender,
        int heightCm,
        TimeProvider timeProvider)
    {
        Result<Player, Error> result = Player.Create(userId, firstName, lastName, birthDate, position, gender, heightCm, timeProvider);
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
            WHERE name IN (
                'Київські Яструби',
                'Подільський Блок',
                'Лівий Берег',
                'Дніпро Хвиля',
                'Одеса Шторм',
                'Generator Team A',
                'Generator Team B',
                'Generator Team C',
                'Generator Team D',
                'Generator Team E',
                'Generator Team F',
                'Generator Team G',
                'Generator Team H');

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

    private static void ThrowSeedError(string action, IdentityResult result)
    {
        string errors = string.Join(", ", result.Errors.Select(error => error.Description));
        throw new InvalidOperationException($"Failed to {action}: {errors}");
    }

    private sealed record DemoPlayerSeed(
        string Email,
        string FirstName,
        string LastName,
        DateOnly BirthDate,
        string Position,
        string Gender,
        int HeightCm);
}
