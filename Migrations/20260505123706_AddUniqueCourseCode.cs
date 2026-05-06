using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SmartTutor.Migrations
{
    /// <inheritdoc />
    public partial class AddUniqueCourseCode : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql(@"
                ;WITH Duplicates AS (
                    SELECT CourseID, CourseCode,
                           ROW_NUMBER() OVER (PARTITION BY CourseCode ORDER BY CourseID) AS RowNum
                    FROM Courses
                    WHERE CourseCode IS NOT NULL
                )
                UPDATE Duplicates
                SET CourseCode = CourseCode + '-' + CAST(RowNum AS NVARCHAR(10))
                WHERE RowNum > 1;
            ");

            migrationBuilder.CreateIndex(
                name: "IX_Courses_CourseCode",
                table: "Courses",
                column: "CourseCode",
                unique: true,
                filter: "[CourseCode] IS NOT NULL");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Courses_CourseCode",
                table: "Courses");
        }
    }
}
