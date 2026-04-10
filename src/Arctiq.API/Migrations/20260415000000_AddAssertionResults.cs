using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Arctiq.API.Migrations
{
    /// <inheritdoc />
    public partial class AddAssertionResults : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "AssertionResultsJson",
                table: "RunCaseResults",
                type: "TEXT",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "AssertionResultsJson",
                table: "RunCaseResults");
        }
    }
}
