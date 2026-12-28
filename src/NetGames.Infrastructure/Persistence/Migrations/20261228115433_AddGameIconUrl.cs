using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace NetGames.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddGameIconUrl : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "IconUrl",
                table: "Games",
                type: "TEXT",
                maxLength: 300,
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "IconUrl",
                table: "Games");
        }
    }
}
