using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace LutzPath.JobApplicationService.Migrations
{
    /// <inheritdoc />
    public partial class MultipleEmployers : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropPrimaryKey(
                name: "PK_Listings",
                table: "Listings");

            migrationBuilder.AlterColumn<long>(
                name: "Id",
                table: "Listings",
                type: "INTEGER",
                nullable: false,
                oldClrType: typeof(long),
                oldType: "INTEGER")
                .OldAnnotation("Sqlite:Autoincrement", true);

            migrationBuilder.AddColumn<string>(
                name: "BoardToken",
                table: "Listings",
                type: "TEXT",
                nullable: false,
                defaultValue: "stripe");

            migrationBuilder.AddColumn<string>(
                name: "Company",
                table: "Listings",
                type: "TEXT",
                nullable: false,
                defaultValue: "Stripe");

            migrationBuilder.AddPrimaryKey(
                name: "PK_Listings",
                table: "Listings",
                columns: new[] { "BoardToken", "Id" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("DELETE FROM Listings WHERE BoardToken <> 'stripe'");
            migrationBuilder.DropPrimaryKey(
                name: "PK_Listings",
                table: "Listings");

            migrationBuilder.DropColumn(
                name: "BoardToken",
                table: "Listings");

            migrationBuilder.DropColumn(
                name: "Company",
                table: "Listings");

            migrationBuilder.AlterColumn<long>(
                name: "Id",
                table: "Listings",
                type: "INTEGER",
                nullable: false,
                oldClrType: typeof(long),
                oldType: "INTEGER")
                .Annotation("Sqlite:Autoincrement", true);

            migrationBuilder.AddPrimaryKey(
                name: "PK_Listings",
                table: "Listings",
                column: "Id");
        }
    }
}
