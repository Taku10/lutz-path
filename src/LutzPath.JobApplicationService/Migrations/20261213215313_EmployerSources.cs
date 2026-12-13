using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace LutzPath.JobApplicationService.Migrations
{
    /// <inheritdoc />
    public partial class EmployerSources : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "EmployerSources",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    Name = table.Column<string>(type: "TEXT", nullable: false),
                    Provider = table.Column<string>(type: "TEXT", nullable: false),
                    BoardToken = table.Column<string>(type: "TEXT", nullable: false),
                    JobHost = table.Column<string>(type: "TEXT", nullable: false),
                    Enabled = table.Column<bool>(type: "INTEGER", nullable: false),
                    LastSuccess = table.Column<DateTimeOffset>(type: "TEXT", nullable: true),
                    LastAttemptFailed = table.Column<bool>(type: "INTEGER", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_EmployerSources", x => x.Id);
                });

            migrationBuilder.CreateIndex(
                name: "IX_EmployerSources_Provider_BoardToken",
                table: "EmployerSources",
                columns: new[] { "Provider", "BoardToken" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "EmployerSources");
        }
    }
}
