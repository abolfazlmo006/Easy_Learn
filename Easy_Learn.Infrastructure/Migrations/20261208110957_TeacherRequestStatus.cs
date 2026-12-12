using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Easy_Learn.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class TeacherRequestStatus : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "RejectReason",
                table: "RequestForTeachers",
                type: "nvarchar(max)",
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "Status",
                table: "RequestForTeachers",
                type: "nvarchar(max)",
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<DateTime>(
                name: "VerifiedTime",
                table: "RequestForTeachers",
                type: "datetime2",
                nullable: true);

            migrationBuilder.UpdateData(
                table: "AspNetRoles",
                keyColumn: "Id",
                keyValue: "a9bd493c-5cf6-4001-bc7a-26344444ba4d",
                column: "ConcurrencyStamp",
                value: "11111111-1111-1111-1111-111111111111");

            migrationBuilder.UpdateData(
                table: "AspNetRoles",
                keyColumn: "Id",
                keyValue: "f9a5f5ac-92a0-41bb-8344-01f12b7f4626",
                column: "ConcurrencyStamp",
                value: "22222222-2222-2222-2222-222222222222");

            migrationBuilder.UpdateData(
                table: "AspNetRoles",
                keyColumn: "Id",
                keyValue: "fe85e993-821b-47c7-807f-1ff608fe3c9b",
                column: "ConcurrencyStamp",
                value: "33333333-3333-3333-3333-333333333333");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "RejectReason",
                table: "RequestForTeachers");

            migrationBuilder.DropColumn(
                name: "Status",
                table: "RequestForTeachers");

            migrationBuilder.DropColumn(
                name: "VerifiedTime",
                table: "RequestForTeachers");

            migrationBuilder.UpdateData(
                table: "AspNetRoles",
                keyColumn: "Id",
                keyValue: "a9bd493c-5cf6-4001-bc7a-26344444ba4d",
                column: "ConcurrencyStamp",
                value: "6baf83a3-a23d-4bf9-8c22-c1ccd3603f34");

            migrationBuilder.UpdateData(
                table: "AspNetRoles",
                keyColumn: "Id",
                keyValue: "f9a5f5ac-92a0-41bb-8344-01f12b7f4626",
                column: "ConcurrencyStamp",
                value: "b11d5405-a5d8-491a-942c-abf5e0d47bc8");

            migrationBuilder.UpdateData(
                table: "AspNetRoles",
                keyColumn: "Id",
                keyValue: "fe85e993-821b-47c7-807f-1ff608fe3c9b",
                column: "ConcurrencyStamp",
                value: "17c02e87-f0b6-4dc9-9b32-8de95fdfe58d");
        }
    }
}
