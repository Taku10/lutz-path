using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace LutzPath.JobApplicationService.Migrations;

public partial class ConfirmMissingListings : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<bool>(
            name: "MissingLastRefresh",
            table: "Listings",
            type: "INTEGER",
            nullable: false,
            defaultValue: false);
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropColumn(name: "MissingLastRefresh", table: "Listings");
    }
}
