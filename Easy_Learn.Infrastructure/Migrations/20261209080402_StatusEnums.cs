using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Easy_Learn.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class StatusEnums : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // Course.Status is now a CourseStatus enum stored as a string. The legacy
            // free-text values were display labels, so derive the moderation state from
            // the effective flags instead, preserving IsSuccess/RejectReason behaviour:
            //   IsSuccess = 1                          -> Approved
            //   IsSuccess = 0 and RejectReason set     -> Rejected
            //   otherwise                              -> Pending
            migrationBuilder.Sql(@"
UPDATE [Courses]
SET [Status] = CASE
    WHEN [IsSuccess] = 1 THEN N'Approved'
    WHEN [RejectReason] IS NOT NULL AND LTRIM(RTRIM([RejectReason])) <> N'' THEN N'Rejected'
    ELSE N'Pending'
END;");

            // RequestForTeachers.Status is now a RequestStatus enum stored as a string.
            // Normalize legacy values so reading every existing row yields a valid enum:
            //   NULL / ''      -> Pending   (the old code treated empty as pending)
            //   Approved       -> Approved
            //   Rejected       -> Rejected
            //   anything else  -> Pending   (safe default)
            migrationBuilder.Sql(@"
UPDATE [RequestForTeachers]
SET [Status] = CASE
    WHEN [Status] IS NULL OR LTRIM(RTRIM([Status])) = N'' THEN N'Pending'
    WHEN UPPER(LTRIM(RTRIM([Status]))) = N'APPROVED' THEN N'Approved'
    WHEN UPPER(LTRIM(RTRIM([Status]))) = N'REJECTED' THEN N'Rejected'
    ELSE N'Pending'
END;");

            // The old column default was '' which would make a future row unreadable as an
            // enum. Replace it with 'Pending'; the existing constraint name is generated,
            // so look it up first.
            migrationBuilder.Sql(@"
DECLARE @statusDefault sysname;
SELECT @statusDefault = dc.name
FROM sys.default_constraints dc
JOIN sys.columns c ON c.object_id = dc.parent_object_id AND c.column_id = dc.parent_column_id
WHERE dc.parent_object_id = OBJECT_ID(N'[RequestForTeachers]') AND c.name = N'Status';
IF @statusDefault IS NOT NULL
    EXEC(N'ALTER TABLE [RequestForTeachers] DROP CONSTRAINT [' + @statusDefault + N']');
ALTER TABLE [RequestForTeachers] ADD CONSTRAINT [DF_RequestForTeachers_Status] DEFAULT N'Pending' FOR [Status];");

            migrationBuilder.DropColumn(
                name: "IsSuccess",
                table: "Courses");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "IsSuccess",
                table: "Courses",
                type: "bit",
                nullable: false,
                defaultValue: false);

            // Restore the legacy flag from the enum. The original free-text Status
            // labels cannot be reconstructed; this is the documented lossy part of Down.
            migrationBuilder.Sql(@"
UPDATE [Courses]
SET [IsSuccess] = CASE WHEN [Status] = N'Approved' THEN 1 ELSE 0 END;");

            migrationBuilder.Sql(@"
IF EXISTS (SELECT 1 FROM sys.default_constraints WHERE name = N'DF_RequestForTeachers_Status')
    ALTER TABLE [RequestForTeachers] DROP CONSTRAINT [DF_RequestForTeachers_Status];
ALTER TABLE [RequestForTeachers] ADD CONSTRAINT [DF_RequestForTeachers_Status] DEFAULT N'' FOR [Status];");
        }
    }
}
