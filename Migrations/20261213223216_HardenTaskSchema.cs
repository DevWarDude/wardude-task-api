using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace WarDudeTaskApi.Migrations
{
    /// <inheritdoc />
    public partial class HardenTaskSchema : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Task_UserId",
                table: "Task");

            migrationBuilder.CreateIndex(
                name: "IX_Task_UserId_CreatedAt_Id",
                table: "Task",
                columns: new[] { "UserId", "CreatedAt", "Id" },
                descending: new[] { false, true, false });

            migrationBuilder.AddCheckConstraint(
                name: "CK_Task_Description",
                table: "Task",
                sql: "char_length(\"Description\") <= 1000");

            migrationBuilder.AddCheckConstraint(
                name: "CK_Task_Title",
                table: "Task",
                sql: "\"Title\" ~ '[^[:space:]]'\nAND char_length(\"Title\") <= 100");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Task_UserId_CreatedAt_Id",
                table: "Task");

            migrationBuilder.DropCheckConstraint(
                name: "CK_Task_Description",
                table: "Task");

            migrationBuilder.DropCheckConstraint(
                name: "CK_Task_Title",
                table: "Task");

            migrationBuilder.CreateIndex(
                name: "IX_Task_UserId",
                table: "Task",
                column: "UserId");
        }
    }
}
