using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace TournamentTeams.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddTournamentPlayerPosition : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "tournament_position",
                schema: "tournament_teams",
                table: "tournament_team_players",
                type: "character varying(64)",
                maxLength: 64,
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "tournament_position",
                schema: "tournament_teams",
                table: "tournament_team_players");
        }
    }
}
