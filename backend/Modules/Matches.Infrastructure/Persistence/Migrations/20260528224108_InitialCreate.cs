using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Matches.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class InitialCreate : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.EnsureSchema(
                name: "matches");

            migrationBuilder.CreateTable(
                name: "matches",
                schema: "matches",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    tournament_id = table.Column<Guid>(type: "uuid", nullable: false),
                    home_tournament_team_id = table.Column<Guid>(type: "uuid", nullable: false),
                    away_tournament_team_id = table.Column<Guid>(type: "uuid", nullable: false),
                    scheduled_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    court = table.Column<string>(type: "character varying(120)", maxLength: 120, nullable: true),
                    status = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    home_sets_won = table.Column<int>(type: "integer", nullable: false),
                    away_sets_won = table.Column<int>(type: "integer", nullable: false),
                    winner_tournament_team_id = table.Column<Guid>(type: "uuid", nullable: true),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    updated_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_matches", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "match_sets",
                schema: "matches",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    match_id = table.Column<Guid>(type: "uuid", nullable: false),
                    set_number = table.Column<int>(type: "integer", nullable: false),
                    home_points = table.Column<int>(type: "integer", nullable: false),
                    away_points = table.Column<int>(type: "integer", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_match_sets", x => x.id);
                    table.ForeignKey(
                        name: "FK_match_sets_matches_match_id",
                        column: x => x.match_id,
                        principalSchema: "matches",
                        principalTable: "matches",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_match_sets_match_id_set_number",
                schema: "matches",
                table: "match_sets",
                columns: new[] { "match_id", "set_number" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_matches_tournament_id_scheduled_at",
                schema: "matches",
                table: "matches",
                columns: new[] { "tournament_id", "scheduled_at" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "match_sets",
                schema: "matches");

            migrationBuilder.DropTable(
                name: "matches",
                schema: "matches");
        }
    }
}
