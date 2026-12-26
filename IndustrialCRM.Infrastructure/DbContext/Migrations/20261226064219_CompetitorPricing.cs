using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace IndustrialCRM.Infrastructure.DbContext.Migrations
{
    /// <inheritdoc />
    public partial class CompetitorPricing : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "Competitors",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    Name = table.Column<string>(type: "TEXT", nullable: false),
                    Enabled = table.Column<bool>(type: "INTEGER", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Competitors", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "CompetitorSources",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    CompetitorId = table.Column<int>(type: "INTEGER", nullable: false),
                    Url = table.Column<string>(type: "TEXT", nullable: false),
                    CategorySlug = table.Column<string>(type: "TEXT", nullable: false),
                    Enabled = table.Column<bool>(type: "INTEGER", nullable: false),
                    IntervalMinutes = table.Column<int>(type: "INTEGER", nullable: false),
                    LastAttemptUtc = table.Column<DateTime>(type: "TEXT", nullable: true),
                    LastSuccessUtc = table.Column<DateTime>(type: "TEXT", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CompetitorSources", x => x.Id);
                    table.ForeignKey(
                        name: "FK_CompetitorSources_Competitors_CompetitorId",
                        column: x => x.CompetitorId,
                        principalTable: "Competitors",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "CompetitorProducts",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    SourceId = table.Column<int>(type: "INTEGER", nullable: false),
                    ExternalKey = table.Column<string>(type: "TEXT", nullable: false),
                    Title = table.Column<string>(type: "TEXT", nullable: false),
                    Mill = table.Column<string>(type: "TEXT", nullable: false),
                    Alias = table.Column<string>(type: "TEXT", nullable: false),
                    Size = table.Column<int>(type: "INTEGER", nullable: false),
                    Grade = table.Column<string>(type: "TEXT", nullable: false),
                    LastSeenUtc = table.Column<DateTime>(type: "TEXT", nullable: false),
                    Ignored = table.Column<bool>(type: "INTEGER", nullable: false),
                    NeedsReview = table.Column<bool>(type: "INTEGER", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CompetitorProducts", x => x.Id);
                    table.ForeignKey(
                        name: "FK_CompetitorProducts_CompetitorSources_SourceId",
                        column: x => x.SourceId,
                        principalTable: "CompetitorSources",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "PriceSyncLogs",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    SourceId = table.Column<int>(type: "INTEGER", nullable: false),
                    AtUtc = table.Column<DateTime>(type: "TEXT", nullable: false),
                    Count = table.Column<int>(type: "INTEGER", nullable: false),
                    Error = table.Column<string>(type: "TEXT", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PriceSyncLogs", x => x.Id);
                    table.ForeignKey(
                        name: "FK_PriceSyncLogs_CompetitorSources_SourceId",
                        column: x => x.SourceId,
                        principalTable: "CompetitorSources",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "CompetitorPriceHistory",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    CompetitorProductId = table.Column<int>(type: "INTEGER", nullable: false),
                    Price = table.Column<decimal>(type: "TEXT", nullable: true),
                    MarketPrice = table.Column<decimal>(type: "TEXT", nullable: true),
                    Unit = table.Column<string>(type: "TEXT", nullable: false),
                    IncludesVat = table.Column<bool>(type: "INTEGER", nullable: false),
                    PublishedUtc = table.Column<DateTime>(type: "TEXT", nullable: false),
                    FetchedUtc = table.Column<DateTime>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CompetitorPriceHistory", x => x.Id);
                    table.ForeignKey(
                        name: "FK_CompetitorPriceHistory_CompetitorProducts_CompetitorProductId",
                        column: x => x.CompetitorProductId,
                        principalTable: "CompetitorProducts",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "ProductCompetitorMaps",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    CompetitorProductId = table.Column<int>(type: "INTEGER", nullable: false),
                    ProductId = table.Column<int>(type: "INTEGER", nullable: false),
                    Automatic = table.Column<bool>(type: "INTEGER", nullable: false),
                    TermsConfirmed = table.Column<bool>(type: "INTEGER", nullable: false),
                    ProductSignature = table.Column<string>(type: "TEXT", nullable: false),
                    ApprovedBy = table.Column<string>(type: "TEXT", nullable: false),
                    ApprovedUtc = table.Column<DateTime>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ProductCompetitorMaps", x => x.Id);
                    table.ForeignKey(
                        name: "FK_ProductCompetitorMaps_CompetitorProducts_CompetitorProductId",
                        column: x => x.CompetitorProductId,
                        principalTable: "CompetitorProducts",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_ProductCompetitorMaps_Products_ProductId",
                        column: x => x.ProductId,
                        principalTable: "Products",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.InsertData(
                table: "Competitors",
                columns: new[] { "Id", "Enabled", "Name" },
                values: new object[] { 1, true, "آهن صد" });

            migrationBuilder.InsertData(
                table: "CompetitorSources",
                columns: new[] { "Id", "CategorySlug", "CompetitorId", "Enabled", "IntervalMinutes", "LastAttemptUtc", "LastSuccessUtc", "Url" },
                values: new object[] { 1, "rebar", 1, true, 15, null, null, "https://ahan100.com/rebar/ribbed-rebar/" });

            migrationBuilder.CreateIndex(
                name: "IX_CompetitorPriceHistory_CompetitorProductId_Id",
                table: "CompetitorPriceHistory",
                columns: new[] { "CompetitorProductId", "Id" });

            migrationBuilder.CreateIndex(
                name: "IX_CompetitorProducts_SourceId_ExternalKey",
                table: "CompetitorProducts",
                columns: new[] { "SourceId", "ExternalKey" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_CompetitorSources_CompetitorId",
                table: "CompetitorSources",
                column: "CompetitorId");

            migrationBuilder.CreateIndex(
                name: "IX_CompetitorSources_Url",
                table: "CompetitorSources",
                column: "Url",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_PriceSyncLogs_SourceId_AtUtc",
                table: "PriceSyncLogs",
                columns: new[] { "SourceId", "AtUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_ProductCompetitorMaps_CompetitorProductId",
                table: "ProductCompetitorMaps",
                column: "CompetitorProductId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_ProductCompetitorMaps_ProductId",
                table: "ProductCompetitorMaps",
                column: "ProductId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "CompetitorPriceHistory");

            migrationBuilder.DropTable(
                name: "PriceSyncLogs");

            migrationBuilder.DropTable(
                name: "ProductCompetitorMaps");

            migrationBuilder.DropTable(
                name: "CompetitorProducts");

            migrationBuilder.DropTable(
                name: "CompetitorSources");

            migrationBuilder.DropTable(
                name: "Competitors");
        }
    }
}
