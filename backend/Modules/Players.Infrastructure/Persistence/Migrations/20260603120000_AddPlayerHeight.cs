using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Players.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddPlayerHeight : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "height_cm",
                schema: "players",
                table: "players",
                type: "integer",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "height_cm",
                schema: "players",
                table: "players");
        }
    }
}
