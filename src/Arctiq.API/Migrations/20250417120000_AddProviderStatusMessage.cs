using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using Arctiq.API.Data;

#nullable disable

namespace Arctiq.API.Migrations
{
    [DbContext(typeof(ArctiqDbContext))]
    [Migration("20260417000000_AddProviderStatusMessage")]
    public class AddProviderStatusMessage : Migration
    {
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "StatusMessage",
                table: "Providers",
                type: "TEXT",
                maxLength: 500,
                nullable: true);
        }

        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "StatusMessage",
                table: "Providers");
        }
    }
}
