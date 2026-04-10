using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Arctiq.API.Migrations
{
    /// <inheritdoc />
    public partial class AddRunCaseResults : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "RunCaseResults",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "TEXT", nullable: false),
                    RunId = table.Column<Guid>(type: "TEXT", nullable: false),
                    CaseId = table.Column<Guid>(type: "TEXT", nullable: false),
                    Status = table.Column<string>(type: "TEXT", maxLength: 20, nullable: false, defaultValue: "pending"),
                    LlmResponse = table.Column<string>(type: "TEXT", nullable: true),
                    Score = table.Column<double>(type: "REAL", nullable: true),
                    LatencySeconds = table.Column<double>(type: "REAL", nullable: true),
                    CostDollars = table.Column<double>(type: "REAL", nullable: true),
                    ErrorMessage = table.Column<string>(type: "TEXT", nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "TEXT", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_RunCaseResults", x => x.Id);
                    table.ForeignKey(
                        name: "FK_RunCaseResults_EvalCases_CaseId",
                        column: x => x.CaseId,
                        principalTable: "EvalCases",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_RunCaseResults_Runs_RunId",
                        column: x => x.RunId,
                        principalTable: "Runs",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_RunCaseResults_CaseId",
                table: "RunCaseResults",
                column: "CaseId");

            migrationBuilder.CreateIndex(
                name: "IX_RunCaseResults_RunId_CaseId",
                table: "RunCaseResults",
                columns: new[] { "RunId", "CaseId" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "RunCaseResults");
        }
    }
}
