using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Matches.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddMatchTemplatesAndScheduleMetadata : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AlterColumn<Guid>(
                name: "home_tournament_team_id",
                schema: "matches",
                table: "matches",
                type: "uuid",
                nullable: true,
                oldClrType: typeof(Guid),
                oldType: "uuid");

            migrationBuilder.AlterColumn<Guid>(
                name: "away_tournament_team_id",
                schema: "matches",
                table: "matches",
                type: "uuid",
                nullable: true,
                oldClrType: typeof(Guid),
                oldType: "uuid");

            migrationBuilder.AddColumn<string>(
                name: "stage",
                schema: "matches",
                table: "matches",
                type: "character varying(64)",
                maxLength: 64,
                nullable: false,
                defaultValue: "Group");

            migrationBuilder.AddColumn<int>(
                name: "round_number",
                schema: "matches",
                table: "matches",
                type: "integer",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "bracket_position",
                schema: "matches",
                table: "matches",
                type: "integer",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "home_placeholder",
                schema: "matches",
                table: "matches",
                type: "character varying(120)",
                maxLength: 120,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "away_placeholder",
                schema: "matches",
                table: "matches",
                type: "character varying(120)",
                maxLength: 120,
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "stage",
                schema: "matches",
                table: "matches");

            migrationBuilder.DropColumn(
                name: "round_number",
                schema: "matches",
                table: "matches");

            migrationBuilder.DropColumn(
                name: "bracket_position",
                schema: "matches",
                table: "matches");

            migrationBuilder.DropColumn(
                name: "home_placeholder",
                schema: "matches",
                table: "matches");

            migrationBuilder.DropColumn(
                name: "away_placeholder",
                schema: "matches",
                table: "matches");

            migrationBuilder.AlterColumn<Guid>(
                name: "home_tournament_team_id",
                schema: "matches",
                table: "matches",
                type: "uuid",
                nullable: false,
                defaultValue: Guid.Empty,
                oldClrType: typeof(Guid),
                oldType: "uuid",
                oldNullable: true);

            migrationBuilder.AlterColumn<Guid>(
                name: "away_tournament_team_id",
                schema: "matches",
                table: "matches",
                type: "uuid",
                nullable: false,
                defaultValue: Guid.Empty,
                oldClrType: typeof(Guid),
                oldType: "uuid",
                oldNullable: true);
        }
    }
}
