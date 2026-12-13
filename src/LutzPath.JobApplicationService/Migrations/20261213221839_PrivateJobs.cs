using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace LutzPath.JobApplicationService.Migrations
{
    /// <inheritdoc />
    public partial class PrivateJobs : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "OwnerId",
                table: "Jobs",
                type: "INTEGER",
                nullable: true);
            migrationBuilder.Sql("""
                UPDATE Jobs SET OwnerId = (
                    SELECT MIN(UserId) FROM Applications WHERE JobId = Jobs.Id
                    HAVING COUNT(DISTINCT UserId) = 1
                )
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "OwnerId",
                table: "Jobs");
        }
    }
}
