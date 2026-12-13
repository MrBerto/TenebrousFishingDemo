using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace TenebrousLands.Management.Data.Migrations
{
    /// <inheritdoc />
    public partial class CustomFish : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "BaseId",
                table: "lake_fish",
                type: "character varying(16)",
                maxLength: 16,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<bool>(
                name: "IsCustom",
                table: "lake_fish",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.CreateTable(
                name: "fish_list_version",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false),
                    Version = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_fish_list_version", x => x.Id);
                });

            migrationBuilder.InsertData(
                table: "fish_list_version",
                columns: new[] { "Id", "Version" },
                values: new object[] { 1, new DateTime(2026, 11, 17, 0, 0, 0, 0, DateTimeKind.Utc) });

            migrationBuilder.UpdateData(
                table: "lake_fish",
                keyColumn: "Id",
                keyValue: "fish1",
                columns: new[] { "BaseId", "IsCustom" },
                values: new object[] { "fish1", false });

            migrationBuilder.UpdateData(
                table: "lake_fish",
                keyColumn: "Id",
                keyValue: "fish2",
                columns: new[] { "BaseId", "IsCustom" },
                values: new object[] { "fish2", false });

            migrationBuilder.UpdateData(
                table: "lake_fish",
                keyColumn: "Id",
                keyValue: "fish3",
                columns: new[] { "BaseId", "IsCustom" },
                values: new object[] { "fish3", false });

            migrationBuilder.UpdateData(
                table: "lake_fish",
                keyColumn: "Id",
                keyValue: "fish8",
                columns: new[] { "BaseId", "IsCustom" },
                values: new object[] { "fish8", false });

            migrationBuilder.UpdateData(
                table: "lake_fish",
                keyColumn: "Id",
                keyValue: "fish9",
                columns: new[] { "BaseId", "IsCustom" },
                values: new object[] { "fish9", false });

            migrationBuilder.CreateIndex(
                name: "IX_lake_fish_Name",
                table: "lake_fish",
                column: "Name",
                unique: true);

            ClampSizesToTheBaseFishLimits(migrationBuilder);
            StartTheVersionAfterAnyEdit(migrationBuilder);
        }

        /// <summary>
        /// The single 0.25-4.0 limit became one per base fish (BaseFishCatalog on 2026-12-12): the carp 0.5-3.0, the
        /// others 0.5-1.5. The numbers are written out so this migration stays as it is if the catalog changes.
        /// </summary>
        private static void ClampSizesToTheBaseFishLimits(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""
                UPDATE lake_fish AS f
                SET "MinSize" = LEAST(GREATEST(f."MinSize", 0.5), l.largest),
                    "MaxSize" = LEAST(GREATEST(f."MaxSize", 0.5), l.largest),
                    "UpdatedAt" = now()
                FROM (SELECT "Id", CASE WHEN "BaseId" = 'fish9' THEN 3.0 ELSE 1.5 END AS largest FROM lake_fish) AS l
                WHERE l."Id" = f."Id"
                  AND (f."MinSize" < 0.5 OR f."MaxSize" < 0.5 OR f."MinSize" > l.largest OR f."MaxSize" > l.largest);
                """);
        }

        /// <summary>
        /// A fresh database keeps the seed version, which the game's built-in list also carries. A database with
        /// edits starts now, so every game downloads the list in its new shape once.
        /// </summary>
        private static void StartTheVersionAfterAnyEdit(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""
                UPDATE fish_list_version
                SET "Version" = now()
                WHERE EXISTS (SELECT 1 FROM lake_fish WHERE "UpdatedAt" > '2026-11-17T00:00:00Z');
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""DELETE FROM lake_fish WHERE "IsCustom";""");

            migrationBuilder.DropTable(
                name: "fish_list_version");

            migrationBuilder.DropIndex(
                name: "IX_lake_fish_Name",
                table: "lake_fish");

            migrationBuilder.DropColumn(
                name: "BaseId",
                table: "lake_fish");

            migrationBuilder.DropColumn(
                name: "IsCustom",
                table: "lake_fish");
        }
    }
}
