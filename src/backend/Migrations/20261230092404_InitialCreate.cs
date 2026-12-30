using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace NewTrending.Migrations;

/// <inheritdoc />
public partial class _20261230092404_InitialCreate : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "Settings",
            columns: table => new
            {
                Key = table.Column<string>(type: "TEXT", maxLength: 100, nullable: false),
                Value = table.Column<string>(type: "TEXT", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_Settings", x => x.Key);
            });

        migrationBuilder.CreateTable(
            name: "TrendingRepos",
            columns: table => new
            {
                Id = table.Column<long>(type: "INTEGER", nullable: false)
                    .Annotation("Sqlite:Autoincrement", true),
                FullName = table.Column<string>(type: "TEXT", maxLength: 200, nullable: false, collation: "NOCASE"),
                Description = table.Column<string>(type: "TEXT", maxLength: 1000, nullable: true),
                Language = table.Column<string>(type: "TEXT", maxLength: 100, nullable: true),
                Stars = table.Column<long>(type: "INTEGER", nullable: false),
                Forks = table.Column<long>(type: "INTEGER", nullable: false),
                StarsToday = table.Column<long>(type: "INTEGER", nullable: false),
                Url = table.Column<string>(type: "TEXT", maxLength: 500, nullable: false),
                CreatedAt = table.Column<DateTime>(type: "TEXT", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_TrendingRepos", x => x.Id);
            });

        migrationBuilder.CreateIndex(
            name: "IX_TrendingRepos_CreatedAt",
            table: "TrendingRepos",
            column: "CreatedAt");

        migrationBuilder.CreateIndex(
            name: "IX_TrendingRepos_FullName",
            table: "TrendingRepos",
            column: "FullName",
            unique: true);
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "Settings");

        migrationBuilder.DropTable(
            name: "TrendingRepos");
    }
}
