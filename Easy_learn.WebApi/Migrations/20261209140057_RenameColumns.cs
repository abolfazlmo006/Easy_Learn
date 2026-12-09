using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Easy_learn.WebApi.Migrations
{
    /// <inheritdoc />
    public partial class RenameColumns : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.RenameColumn(
                name: "Title_Video",
                table: "Videos",
                newName: "VideoTitle");

            migrationBuilder.RenameColumn(
                name: "Address_Video",
                table: "Videos",
                newName: "VideoAddress");

            migrationBuilder.RenameColumn(
                name: "Descrption",
                table: "RequestForTeachers",
                newName: "Description");

            migrationBuilder.RenameColumn(
                name: "Total_Price",
                table: "Orders",
                newName: "TotalPrice");

            migrationBuilder.RenameColumn(
                name: "Finaly",
                table: "Orders",
                newName: "FinalPrice");

            migrationBuilder.RenameColumn(
                name: "Short_Description",
                table: "Courses",
                newName: "ShortDescription");

            migrationBuilder.RenameColumn(
                name: "Level_Course",
                table: "Courses",
                newName: "CourseLevel");

            migrationBuilder.RenameColumn(
                name: "ModifilyTime",
                table: "Comments",
                newName: "ModifiedAt");

            migrationBuilder.RenameColumn(
                name: "ModifilyTime",
                table: "CommentReplies",
                newName: "ModifiedAt");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.RenameColumn(
                name: "VideoTitle",
                table: "Videos",
                newName: "Title_Video");

            migrationBuilder.RenameColumn(
                name: "VideoAddress",
                table: "Videos",
                newName: "Address_Video");

            migrationBuilder.RenameColumn(
                name: "Description",
                table: "RequestForTeachers",
                newName: "Descrption");

            migrationBuilder.RenameColumn(
                name: "TotalPrice",
                table: "Orders",
                newName: "Total_Price");

            migrationBuilder.RenameColumn(
                name: "FinalPrice",
                table: "Orders",
                newName: "Finaly");

            migrationBuilder.RenameColumn(
                name: "ShortDescription",
                table: "Courses",
                newName: "Short_Description");

            migrationBuilder.RenameColumn(
                name: "CourseLevel",
                table: "Courses",
                newName: "Level_Course");

            migrationBuilder.RenameColumn(
                name: "ModifiedAt",
                table: "Comments",
                newName: "ModifilyTime");

            migrationBuilder.RenameColumn(
                name: "ModifiedAt",
                table: "CommentReplies",
                newName: "ModifilyTime");
        }
    }
}
