using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace LutzPath.JobApplicationService.Migrations
{
    /// <inheritdoc />
    public partial class ApplicationHistory : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "StatusEvents",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    ApplicationId = table.Column<int>(type: "INTEGER", nullable: false),
                    Status = table.Column<string>(type: "TEXT", nullable: false),
                    ChangedUtc = table.Column<DateTime>(type: "TEXT", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_StatusEvents", x => x.Id);
                    table.ForeignKey(
                        name: "FK_StatusEvents_Applications_ApplicationId",
                        column: x => x.ApplicationId,
                        principalTable: "Applications",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_StatusEvents_ApplicationId",
                table: "StatusEvents",
                column: "ApplicationId");

            // Preserve the current status without inventing a transition date for legacy rows.
            // SQLite triggers also capture imports and bulk updates in the same transaction.
            migrationBuilder.Sql("""
                INSERT INTO StatusEvents (ApplicationId, Status)
                    SELECT Id, Status FROM Applications;
                CREATE TRIGGER ApplicationCreated AFTER INSERT ON Applications
                BEGIN
                    INSERT INTO StatusEvents (ApplicationId, Status, ChangedUtc)
                        VALUES (NEW.Id, NEW.Status, CURRENT_TIMESTAMP);
                END;
                CREATE TRIGGER ApplicationStatusChanged AFTER UPDATE OF Status ON Applications
                WHEN OLD.Status <> NEW.Status
                BEGIN
                    INSERT INTO StatusEvents (ApplicationId, Status, ChangedUtc)
                        VALUES (NEW.Id, NEW.Status, CURRENT_TIMESTAMP);
                END;
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("DROP TRIGGER ApplicationCreated; DROP TRIGGER ApplicationStatusChanged;");
            migrationBuilder.DropTable(
                name: "StatusEvents");
        }
    }
}
