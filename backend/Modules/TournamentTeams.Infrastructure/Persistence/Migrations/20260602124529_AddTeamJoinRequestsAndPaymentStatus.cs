using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace TournamentTeams.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddTeamJoinRequestsAndPaymentStatus : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "payment_status",
                schema: "tournament_teams",
                table: "tournament_teams",
                type: "character varying(64)",
                maxLength: 64,
                nullable: false,
                defaultValue: "Unpaid");

            migrationBuilder.CreateTable(
                name: "tournament_team_join_requests",
                schema: "tournament_teams",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    tournament_id = table.Column<Guid>(type: "uuid", nullable: false),
                    tournament_team_id = table.Column<Guid>(type: "uuid", nullable: false),
                    player_id = table.Column<Guid>(type: "uuid", nullable: false),
                    status = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    updated_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_tournament_team_join_requests", x => x.id);
                });

            migrationBuilder.CreateIndex(
                name: "IX_tournament_team_join_requests_tournament_id_player_id_status",
                schema: "tournament_teams",
                table: "tournament_team_join_requests",
                columns: new[] { "tournament_id", "player_id", "status" });

            migrationBuilder.CreateIndex(
                name: "IX_tournament_team_join_requests_tournament_team_id_player_id_~",
                schema: "tournament_teams",
                table: "tournament_team_join_requests",
                columns: new[] { "tournament_team_id", "player_id", "status" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "tournament_team_join_requests",
                schema: "tournament_teams");

            migrationBuilder.DropColumn(
                name: "payment_status",
                schema: "tournament_teams",
                table: "tournament_teams");
        }
    }
}
