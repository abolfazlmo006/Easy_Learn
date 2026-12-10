using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Easy_Learn.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class QueryIndexes : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Orders_UserId",
                table: "Orders");

            migrationBuilder.DropIndex(
                name: "IX_Notifications_UserId",
                table: "Notifications");

            migrationBuilder.DropIndex(
                name: "IX_Courses_CategoryId",
                table: "Courses");

            migrationBuilder.DropIndex(
                name: "IX_Courses_TeacherId",
                table: "Courses");

            migrationBuilder.DropIndex(
                name: "IX_CommentReactions_CommentId",
                table: "CommentReactions");

            migrationBuilder.CreateIndex(
                name: "IX_Orders_UserId_BuyTime",
                table: "Orders",
                columns: new[] { "UserId", "BuyTime" });

            migrationBuilder.CreateIndex(
                name: "IX_Notifications_UserId_DateTime",
                table: "Notifications",
                columns: new[] { "UserId", "DateTime" });

            migrationBuilder.CreateIndex(
                name: "IX_Courses_CategoryId_Status",
                table: "Courses",
                columns: new[] { "CategoryId", "Status" });

            migrationBuilder.CreateIndex(
                name: "IX_Courses_TeacherId_Status",
                table: "Courses",
                columns: new[] { "TeacherId", "Status" });

            // The unique index cannot be created while duplicate (CommentId, UserId)
            // reactions exist. Keep the lowest Id per pair; the rest are duplicates
            // of the same user's reaction to the same comment.
            migrationBuilder.Sql(
                """
                ;WITH Duplicates AS (
                    SELECT [Id],
                           ROW_NUMBER() OVER (
                               PARTITION BY [CommentId], [UserId]
                               ORDER BY [Id]) AS [RowNumber]
                    FROM [CommentReactions]
                )
                DELETE FROM Duplicates WHERE [RowNumber] > 1;
                """);

            migrationBuilder.CreateIndex(
                name: "IX_CommentReactions_CommentId_UserId",
                table: "CommentReactions",
                columns: new[] { "CommentId", "UserId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_AuditLogs_DateTime",
                table: "AuditLogs",
                column: "DateTime");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Orders_UserId_BuyTime",
                table: "Orders");

            migrationBuilder.DropIndex(
                name: "IX_Notifications_UserId_DateTime",
                table: "Notifications");

            migrationBuilder.DropIndex(
                name: "IX_Courses_CategoryId_Status",
                table: "Courses");

            migrationBuilder.DropIndex(
                name: "IX_Courses_TeacherId_Status",
                table: "Courses");

            migrationBuilder.DropIndex(
                name: "IX_CommentReactions_CommentId_UserId",
                table: "CommentReactions");

            migrationBuilder.DropIndex(
                name: "IX_AuditLogs_DateTime",
                table: "AuditLogs");

            migrationBuilder.CreateIndex(
                name: "IX_Orders_UserId",
                table: "Orders",
                column: "UserId");

            migrationBuilder.CreateIndex(
                name: "IX_Notifications_UserId",
                table: "Notifications",
                column: "UserId");

            migrationBuilder.CreateIndex(
                name: "IX_Courses_CategoryId",
                table: "Courses",
                column: "CategoryId");

            migrationBuilder.CreateIndex(
                name: "IX_Courses_TeacherId",
                table: "Courses",
                column: "TeacherId");

            migrationBuilder.CreateIndex(
                name: "IX_CommentReactions_CommentId",
                table: "CommentReactions",
                column: "CommentId");
        }
    }
}
