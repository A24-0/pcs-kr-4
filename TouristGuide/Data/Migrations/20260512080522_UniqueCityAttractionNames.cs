using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace TouristGuide.Data.Migrations
{
    /// <inheritdoc />
    public partial class UniqueCityAttractionNames : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Cities_Name",
                table: "Cities");

            migrationBuilder.DropIndex(
                name: "IX_Cities_Region",
                table: "Cities");

            migrationBuilder.DropIndex(
                name: "IX_Attractions_CityId",
                table: "Attractions");

            migrationBuilder.CreateIndex(
                name: "IX_Cities_Name_Region",
                table: "Cities",
                columns: new[] { "Name", "Region" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Attractions_CityId_Name",
                table: "Attractions",
                columns: new[] { "CityId", "Name" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Cities_Name_Region",
                table: "Cities");

            migrationBuilder.DropIndex(
                name: "IX_Attractions_CityId_Name",
                table: "Attractions");

            migrationBuilder.CreateIndex(
                name: "IX_Cities_Name",
                table: "Cities",
                column: "Name");

            migrationBuilder.CreateIndex(
                name: "IX_Cities_Region",
                table: "Cities",
                column: "Region");

            migrationBuilder.CreateIndex(
                name: "IX_Attractions_CityId",
                table: "Attractions",
                column: "CityId");
        }
    }
}
