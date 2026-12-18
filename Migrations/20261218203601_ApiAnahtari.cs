using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace VetKlinik.Migrations
{
    /// <inheritdoc />
    public partial class ApiAnahtari : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "ApiAnahtariOzeti",
                table: "AspNetUsers",
                type: "TEXT",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_AspNetUsers_ApiAnahtariOzeti",
                table: "AspNetUsers",
                column: "ApiAnahtariOzeti",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_AspNetUsers_ApiAnahtariOzeti",
                table: "AspNetUsers");

            migrationBuilder.DropColumn(
                name: "ApiAnahtariOzeti",
                table: "AspNetUsers");
        }
    }
}
