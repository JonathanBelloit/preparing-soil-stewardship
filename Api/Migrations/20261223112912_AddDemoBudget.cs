using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Stewardship.Migrations
{
    /// <inheritdoc />
    public partial class AddDemoBudget : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "DemoBudgets",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    ChurchId = table.Column<int>(type: "int", nullable: false),
                    Limit = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    Version = table.Column<long>(type: "bigint", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_DemoBudgets", x => x.Id);
                    table.ForeignKey(
                        name: "FK_DemoBudgets_Churches_ChurchId",
                        column: x => x.ChurchId,
                        principalTable: "Churches",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "DemoExpenses",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    DemoBudgetId = table.Column<int>(type: "int", nullable: false),
                    Purpose = table.Column<string>(type: "nvarchar(80)", maxLength: 80, nullable: false),
                    Amount = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    Status = table.Column<string>(type: "nvarchar(16)", maxLength: 16, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_DemoExpenses", x => x.Id);
                    table.ForeignKey(
                        name: "FK_DemoExpenses_DemoBudgets_DemoBudgetId",
                        column: x => x.DemoBudgetId,
                        principalTable: "DemoBudgets",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_DemoBudgets_ChurchId",
                table: "DemoBudgets",
                column: "ChurchId");

            migrationBuilder.CreateIndex(
                name: "IX_DemoExpenses_DemoBudgetId_Status",
                table: "DemoExpenses",
                columns: new[] { "DemoBudgetId", "Status" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "DemoExpenses");

            migrationBuilder.DropTable(
                name: "DemoBudgets");
        }
    }
}
