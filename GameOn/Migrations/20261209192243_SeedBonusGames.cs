using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace GameOn.Migrations
{
    /// <inheritdoc />
    public partial class SeedBonusGames : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.InsertData(
                table: "Games",
                columns: new[] { "GameId", "Description", "Name", "Rules" },
                values: new object[,]
                {
                    { 2, "Duel de robots au tour par tour, à deux sur le même poste.", "Battle Robot", "Répartissez 10 points entre vie, armure, dégâts et dextérité, puis attaquez, défendez ou rechargez à chaque tour. Le premier robot détruit perd." },
                    { 3, "Les zombies de Call of Duty: Black Ops, dans le navigateur.", "Black Ops", "Survivez au plus grand nombre de manches face aux vagues de zombies." }
                });

            migrationBuilder.InsertData(
                table: "DepartmentGames",
                columns: new[] { "DepartmentId", "GameId" },
                values: new object[,]
                {
                    { 1, 2 },
                    { 1, 3 },
                    { 2, 2 },
                    { 2, 3 },
                    { 3, 2 },
                    { 3, 3 },
                    { 4, 2 },
                    { 4, 3 },
                    { 5, 2 },
                    { 5, 3 },
                    { 6, 2 },
                    { 6, 3 },
                    { 7, 2 },
                    { 7, 3 },
                    { 8, 2 },
                    { 8, 3 },
                    { 9, 2 },
                    { 9, 3 },
                    { 10, 2 },
                    { 10, 3 }
                });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DeleteData(
                table: "DepartmentGames",
                keyColumns: new[] { "DepartmentId", "GameId" },
                keyValues: new object[] { 1, 2 });

            migrationBuilder.DeleteData(
                table: "DepartmentGames",
                keyColumns: new[] { "DepartmentId", "GameId" },
                keyValues: new object[] { 1, 3 });

            migrationBuilder.DeleteData(
                table: "DepartmentGames",
                keyColumns: new[] { "DepartmentId", "GameId" },
                keyValues: new object[] { 2, 2 });

            migrationBuilder.DeleteData(
                table: "DepartmentGames",
                keyColumns: new[] { "DepartmentId", "GameId" },
                keyValues: new object[] { 2, 3 });

            migrationBuilder.DeleteData(
                table: "DepartmentGames",
                keyColumns: new[] { "DepartmentId", "GameId" },
                keyValues: new object[] { 3, 2 });

            migrationBuilder.DeleteData(
                table: "DepartmentGames",
                keyColumns: new[] { "DepartmentId", "GameId" },
                keyValues: new object[] { 3, 3 });

            migrationBuilder.DeleteData(
                table: "DepartmentGames",
                keyColumns: new[] { "DepartmentId", "GameId" },
                keyValues: new object[] { 4, 2 });

            migrationBuilder.DeleteData(
                table: "DepartmentGames",
                keyColumns: new[] { "DepartmentId", "GameId" },
                keyValues: new object[] { 4, 3 });

            migrationBuilder.DeleteData(
                table: "DepartmentGames",
                keyColumns: new[] { "DepartmentId", "GameId" },
                keyValues: new object[] { 5, 2 });

            migrationBuilder.DeleteData(
                table: "DepartmentGames",
                keyColumns: new[] { "DepartmentId", "GameId" },
                keyValues: new object[] { 5, 3 });

            migrationBuilder.DeleteData(
                table: "DepartmentGames",
                keyColumns: new[] { "DepartmentId", "GameId" },
                keyValues: new object[] { 6, 2 });

            migrationBuilder.DeleteData(
                table: "DepartmentGames",
                keyColumns: new[] { "DepartmentId", "GameId" },
                keyValues: new object[] { 6, 3 });

            migrationBuilder.DeleteData(
                table: "DepartmentGames",
                keyColumns: new[] { "DepartmentId", "GameId" },
                keyValues: new object[] { 7, 2 });

            migrationBuilder.DeleteData(
                table: "DepartmentGames",
                keyColumns: new[] { "DepartmentId", "GameId" },
                keyValues: new object[] { 7, 3 });

            migrationBuilder.DeleteData(
                table: "DepartmentGames",
                keyColumns: new[] { "DepartmentId", "GameId" },
                keyValues: new object[] { 8, 2 });

            migrationBuilder.DeleteData(
                table: "DepartmentGames",
                keyColumns: new[] { "DepartmentId", "GameId" },
                keyValues: new object[] { 8, 3 });

            migrationBuilder.DeleteData(
                table: "DepartmentGames",
                keyColumns: new[] { "DepartmentId", "GameId" },
                keyValues: new object[] { 9, 2 });

            migrationBuilder.DeleteData(
                table: "DepartmentGames",
                keyColumns: new[] { "DepartmentId", "GameId" },
                keyValues: new object[] { 9, 3 });

            migrationBuilder.DeleteData(
                table: "DepartmentGames",
                keyColumns: new[] { "DepartmentId", "GameId" },
                keyValues: new object[] { 10, 2 });

            migrationBuilder.DeleteData(
                table: "DepartmentGames",
                keyColumns: new[] { "DepartmentId", "GameId" },
                keyValues: new object[] { 10, 3 });

            migrationBuilder.DeleteData(
                table: "Games",
                keyColumn: "GameId",
                keyValue: 2);

            migrationBuilder.DeleteData(
                table: "Games",
                keyColumn: "GameId",
                keyValue: 3);
        }
    }
}
