using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace TournamentTeams.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class InitialCreate : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.EnsureSchema(
                name: "tournament_teams");

            migrationBuilder.CreateTable(
                name: "tournament_team_players",
                schema: "tournament_teams",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    tournament_id = table.Column<Guid>(type: "uuid", nullable: false),
                    tournament_team_id = table.Column<Guid>(type: "uuid", nullable: false),
                    player_id = table.Column<Guid>(type: "uuid", nullable: false),
                    is_captain = table.Column<bool>(type: "boolean", nullable: false),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_tournament_team_players", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "tournament_teams",
                schema: "tournament_teams",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    tournament_id = table.Column<Guid>(type: "uuid", nullable: false),
                    name = table.Column<string>(type: "character varying(160)", maxLength: 160, nullable: false),
                    captain_player_id = table.Column<Guid>(type: "uuid", nullable: true),
                    status = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    updated_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_tournament_teams", x => x.id);
                });

            migrationBuilder.CreateIndex(
                name: "IX_tournament_team_players_tournament_id_player_id",
                schema: "tournament_teams",
                table: "tournament_team_players",
                columns: new[] { "tournament_id", "player_id" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_tournament_team_players_tournament_team_id_player_id",
                schema: "tournament_teams",
                table: "tournament_team_players",
                columns: new[] { "tournament_team_id", "player_id" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_tournament_teams_tournament_id_name",
                schema: "tournament_teams",
                table: "tournament_teams",
                columns: new[] { "tournament_id", "name" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "tournament_team_players",
                schema: "tournament_teams");

            migrationBuilder.DropTable(
                name: "tournament_teams",
                schema: "tournament_teams");
        }
    }
}
