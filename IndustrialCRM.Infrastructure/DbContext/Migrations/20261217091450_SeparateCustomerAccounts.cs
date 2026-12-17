using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace IndustrialCRM.Infrastructure.DbContext.Migrations
{
    /// <inheritdoc />
    public partial class SeparateCustomerAccounts : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "Customers",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    Type = table.Column<byte>(type: "INTEGER", nullable: false),
                    FirstName = table.Column<string>(type: "TEXT", nullable: false),
                    LastName = table.Column<string>(type: "TEXT", nullable: false),
                    NationalCode = table.Column<string>(type: "TEXT", nullable: true),
                    CompanyName = table.Column<string>(type: "TEXT", nullable: true),
                    CompanyNationalId = table.Column<string>(type: "TEXT", nullable: true),
                    EconomicCode = table.Column<string>(type: "TEXT", nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "TEXT", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "TEXT", nullable: true),
                    IsDeleted = table.Column<bool>(type: "INTEGER", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Customers", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "CustomerAddresses",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    CustomerId = table.Column<int>(type: "INTEGER", nullable: false),
                    Title = table.Column<string>(type: "TEXT", nullable: false),
                    Province = table.Column<string>(type: "TEXT", nullable: false),
                    City = table.Column<string>(type: "TEXT", nullable: false),
                    AddressLine = table.Column<string>(type: "TEXT", nullable: false),
                    PostalCode = table.Column<string>(type: "TEXT", nullable: true),
                    ReceiverName = table.Column<string>(type: "TEXT", nullable: true),
                    ReceiverPhone = table.Column<string>(type: "TEXT", nullable: true),
                    IsDefault = table.Column<bool>(type: "INTEGER", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CustomerAddresses", x => x.Id);
                    table.ForeignKey(
                        name: "FK_CustomerAddresses_Customers_CustomerId",
                        column: x => x.CustomerId,
                        principalTable: "Customers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            // Alter Users in place to preserve the Identity tables that reference it.
            migrationBuilder.Sql("""
                ALTER TABLE "Users" ADD COLUMN "CustomerId" INTEGER
                    CONSTRAINT "FK_Users_Customers_CustomerId" REFERENCES "Customers" ("Id") ON DELETE RESTRICT;

                INSERT INTO "Customers" (
                    "Id", "Type", "FirstName", "LastName", "NationalCode", "CompanyName",
                    "CompanyNationalId", "EconomicCode", "CreatedAt", "UpdatedAt", "IsDeleted"
                )
                SELECT u."Id",
                    CASE WHEN NULLIF(TRIM(u."CompanyName"), '') IS NOT NULL
                           OR NULLIF(TRIM(u."CompanyNationalId"), '') IS NOT NULL
                           OR NULLIF(TRIM(u."EconomicCode"), '') IS NOT NULL
                         THEN 2 ELSE 1 END,
                    u."FirstName", u."LastName", u."NationalCode", u."CompanyName",
                    u."CompanyNationalId", u."EconomicCode", u."CreatedAtUtc", u."ModifiedAtUtc", u."IsDeleted"
                FROM "Users" u
                WHERE u."NationalCode" IS NOT NULL OR u."CompanyName" IS NOT NULL
                   OR u."CompanyNationalId" IS NOT NULL OR u."EconomicCode" IS NOT NULL
                   OR EXISTS (SELECT 1 FROM "UserAddresses" a WHERE a."UserId" = u."Id")
                   OR EXISTS (
                        SELECT 1
                        FROM "UserRoles" ur JOIN "Roles" r ON r."Id" = ur."RoleId"
                        WHERE ur."UserId" = u."Id"
                          AND (r."NormalizedName" = 'CUSTOMER' OR r."Name" = 'Customer' COLLATE NOCASE)
                   );

                UPDATE "Users" SET "CustomerId" = "Id"
                WHERE "Id" IN (SELECT "Id" FROM "Customers");

                INSERT INTO "CustomerAddresses" (
                    "Id", "CustomerId", "Title", "Province", "City", "AddressLine",
                    "PostalCode", "ReceiverName", "ReceiverPhone", "IsDefault"
                )
                SELECT a."Id", u."CustomerId", a."Title", a."Province", a."City", a."AddressLine",
                    a."PostalCode", a."ReceiverName", a."ReceiverPhone", a."IsDefault"
                FROM "UserAddresses" a JOIN "Users" u ON u."Id" = a."UserId";

                CREATE TEMP TABLE "__VerifyCustomerAddressCopy" (
                    "Passed" INTEGER NOT NULL CONSTRAINT "AllLegacyAddressesCopied" CHECK ("Passed" = 1)
                );
                INSERT INTO "__VerifyCustomerAddressCopy"
                SELECT (SELECT COUNT(*) FROM "UserAddresses") = (SELECT COUNT(*) FROM "CustomerAddresses");
                DROP TABLE "__VerifyCustomerAddressCopy";
                """);

            PreserveAddressSequence(migrationBuilder, "UserAddresses", "CustomerAddresses");
            migrationBuilder.DropTable(name: "UserAddresses");

            migrationBuilder.Sql("""
                ALTER TABLE "Users" DROP COLUMN "CompanyName";
                ALTER TABLE "Users" DROP COLUMN "CompanyNationalId";
                ALTER TABLE "Users" DROP COLUMN "EconomicCode";
                ALTER TABLE "Users" DROP COLUMN "NationalCode";
                """);

            migrationBuilder.CreateIndex(
                name: "IX_Users_CustomerId",
                table: "Users",
                column: "CustomerId");

            migrationBuilder.CreateIndex(
                name: "IX_CustomerAddresses_CustomerId",
                table: "CustomerAddresses",
                column: "CustomerId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            // The old schema can only represent a profile stored on its original account.
            migrationBuilder.Sql("""
                CREATE TEMP TABLE "__VerifyLegacyCustomerShape" (
                    "Passed" INTEGER NOT NULL CONSTRAINT "CustomersMustFitTheLegacyAccountModel" CHECK ("Passed" = 1)
                );
                INSERT INTO "__VerifyLegacyCustomerShape"
                SELECT NOT EXISTS (
                    SELECT 1
                    FROM "Customers" c LEFT JOIN "Users" u ON u."Id" = c."Id" AND u."CustomerId" = c."Id"
                    WHERE u."Id" IS NULL
                       OR (SELECT COUNT(*) FROM "Users" related WHERE related."CustomerId" = c."Id") <> 1
                       OR c."FirstName" IS NOT u."FirstName" OR c."LastName" IS NOT u."LastName"
                       OR c."CreatedAt" IS NOT u."CreatedAtUtc" OR c."UpdatedAt" IS NOT u."ModifiedAtUtc"
                       OR c."IsDeleted" IS NOT u."IsDeleted"
                       OR c."Type" <> CASE WHEN NULLIF(TRIM(c."CompanyName"), '') IS NOT NULL
                                             OR NULLIF(TRIM(c."CompanyNationalId"), '') IS NOT NULL
                                             OR NULLIF(TRIM(c."EconomicCode"), '') IS NOT NULL
                                           THEN 2 ELSE 1 END
                );
                DROP TABLE "__VerifyLegacyCustomerShape";
                """);

            migrationBuilder.AddColumn<string>(
                name: "CompanyName",
                table: "Users",
                type: "TEXT",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "CompanyNationalId",
                table: "Users",
                type: "TEXT",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "EconomicCode",
                table: "Users",
                type: "TEXT",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "NationalCode",
                table: "Users",
                type: "TEXT",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "UserAddresses",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    UserId = table.Column<int>(type: "INTEGER", nullable: false),
                    AddressLine = table.Column<string>(type: "TEXT", nullable: false),
                    City = table.Column<string>(type: "TEXT", nullable: false),
                    IsDefault = table.Column<bool>(type: "INTEGER", nullable: false),
                    PostalCode = table.Column<string>(type: "TEXT", nullable: true),
                    Province = table.Column<string>(type: "TEXT", nullable: false),
                    ReceiverName = table.Column<string>(type: "TEXT", nullable: true),
                    ReceiverPhone = table.Column<string>(type: "TEXT", nullable: true),
                    Title = table.Column<string>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_UserAddresses", x => x.Id);
                    table.ForeignKey(
                        name: "FK_UserAddresses_Users_UserId",
                        column: x => x.UserId,
                        principalTable: "Users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.Sql("""
                UPDATE "Users" AS u
                SET ("CompanyName", "CompanyNationalId", "EconomicCode", "NationalCode") = (
                    SELECT c."CompanyName", c."CompanyNationalId", c."EconomicCode", c."NationalCode"
                    FROM "Customers" c WHERE c."Id" = u."CustomerId"
                )
                WHERE u."CustomerId" IS NOT NULL;

                INSERT INTO "UserAddresses" (
                    "Id", "UserId", "Title", "Province", "City", "AddressLine",
                    "PostalCode", "ReceiverName", "ReceiverPhone", "IsDefault"
                )
                SELECT a."Id", u."Id", a."Title", a."Province", a."City", a."AddressLine",
                    a."PostalCode", a."ReceiverName", a."ReceiverPhone", a."IsDefault"
                FROM "CustomerAddresses" a JOIN "Users" u ON u."CustomerId" = a."CustomerId";
                """);

            PreserveAddressSequence(migrationBuilder, "CustomerAddresses", "UserAddresses");
            migrationBuilder.CreateIndex(
                name: "IX_UserAddresses_UserId",
                table: "UserAddresses",
                column: "UserId");

            migrationBuilder.DropTable(name: "CustomerAddresses");
            migrationBuilder.DropIndex(name: "IX_Users_CustomerId", table: "Users");
            migrationBuilder.Sql("""ALTER TABLE "Users" DROP COLUMN "CustomerId";""");
            migrationBuilder.DropTable(name: "Customers");
        }

        private static void PreserveAddressSequence(MigrationBuilder migrationBuilder, string source, string destination)
        {
            migrationBuilder.Sql($"""
                INSERT INTO "sqlite_sequence" ("name", "seq")
                SELECT '{destination}', "seq" FROM "sqlite_sequence"
                WHERE "name" = '{source}' AND NOT EXISTS (
                    SELECT 1 FROM "sqlite_sequence" WHERE "name" = '{destination}'
                );

                UPDATE "sqlite_sequence"
                SET "seq" = MAX("seq", COALESCE((
                    SELECT "seq" FROM "sqlite_sequence" WHERE "name" = '{source}'
                ), 0))
                WHERE "name" = '{destination}';
                """);
        }
    }
}
