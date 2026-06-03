using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Players.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddPlayerGender : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "gender",
                schema: "players",
                table: "players",
                type: "character varying(32)",
                maxLength: 32,
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "gender",
                schema: "players",
                table: "players");
        }
    }
}
