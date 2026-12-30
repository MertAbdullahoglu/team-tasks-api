using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace TeamTasks.Api.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddWorkloadReportIndexes : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Tasks_AssigneeId",
                table: "Tasks");

            migrationBuilder.DropIndex(
                name: "IX_StatusChanges_TaskItemId",
                table: "StatusChanges");

            migrationBuilder.CreateIndex(
                name: "IX_Tasks_AssigneeId_Status_DueDate",
                table: "Tasks",
                columns: new[] { "AssigneeId", "Status", "DueDate" });

            migrationBuilder.CreateIndex(
                name: "IX_StatusChanges_TaskItemId_ToStatus_ChangedAt",
                table: "StatusChanges",
                columns: new[] { "TaskItemId", "ToStatus", "ChangedAt" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Tasks_AssigneeId_Status_DueDate",
                table: "Tasks");

            migrationBuilder.DropIndex(
                name: "IX_StatusChanges_TaskItemId_ToStatus_ChangedAt",
                table: "StatusChanges");

            migrationBuilder.CreateIndex(
                name: "IX_Tasks_AssigneeId",
                table: "Tasks",
                column: "AssigneeId");

            migrationBuilder.CreateIndex(
                name: "IX_StatusChanges_TaskItemId",
                table: "StatusChanges",
                column: "TaskItemId");
        }
    }
}
