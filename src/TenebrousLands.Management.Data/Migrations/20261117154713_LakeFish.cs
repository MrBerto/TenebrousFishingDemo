using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace TenebrousLands.Management.Data.Migrations
{
    /// <inheritdoc />
    public partial class LakeFish : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "lake_fish",
                columns: table => new
                {
                    Id = table.Column<string>(type: "character varying(16)", maxLength: 16, nullable: false),
                    Name = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    Tint = table.Column<string>(type: "character(7)", fixedLength: true, maxLength: 7, nullable: false),
                    MinSize = table.Column<float>(type: "real", nullable: false),
                    MaxSize = table.Column<float>(type: "real", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_lake_fish", x => x.Id);
                });

            migrationBuilder.InsertData(
                table: "lake_fish",
                columns: new[] { "Id", "MaxSize", "MinSize", "Name", "Tint", "UpdatedAt" },
                values: new object[,]
                {
                    { "fish1", 1f, 1f, "Chub", "#FFFFFF", new DateTime(2026, 11, 17, 0, 0, 0, 0, DateTimeKind.Utc) },
                    { "fish2", 1f, 1f, "Rainbow Trout", "#FFFFFF", new DateTime(2026, 11, 17, 0, 0, 0, 0, DateTimeKind.Utc) },
                    { "fish3", 1f, 1f, "Sea Trout", "#FFFFFF", new DateTime(2026, 11, 17, 0, 0, 0, 0, DateTimeKind.Utc) },
                    { "fish8", 1f, 1f, "Northern Pike", "#FFFFFF", new DateTime(2026, 11, 17, 0, 0, 0, 0, DateTimeKind.Utc) },
                    { "fish9", 1f, 1f, "Common Carp", "#FFFFFF", new DateTime(2026, 11, 17, 0, 0, 0, 0, DateTimeKind.Utc) }
                });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "lake_fish");
        }
    }
}
