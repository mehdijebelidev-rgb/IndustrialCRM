using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace IndustrialCRM.Infrastructure.DbContext.Migrations
{
    /// <inheritdoc />
    public partial class SteelSpecifications : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "Specifications",
                table: "CompetitorProducts",
                type: "TEXT",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Unit",
                table: "CompetitorProducts",
                type: "TEXT",
                nullable: false,
                defaultValue: "کیلوگرم");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "Specifications",
                table: "CompetitorProducts");

            migrationBuilder.DropColumn(
                name: "Unit",
                table: "CompetitorProducts");
        }
    }
}
