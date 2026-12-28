using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace web.data.Migrations
{
    /// <inheritdoc />
    public partial class CourseFormat2 : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "Kind",
                table: "CourseFiles");

            migrationBuilder.AddColumn<double>(
                name: "Minutes",
                table: "CourseSlides",
                type: "REAL",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Folders",
                table: "Courses",
                type: "TEXT",
                maxLength: 100000,
                nullable: false,
                defaultValue: "[]");

            migrationBuilder.AddColumn<int>(
                name: "FormatVersion",
                table: "Courses",
                type: "INTEGER",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<DateTime>(
                name: "SlidesCorrectedAt",
                table: "Courses",
                type: "TEXT",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "SlidesVersion",
                table: "Courses",
                type: "TEXT",
                nullable: false,
                defaultValue: new Guid("00000000-0000-0000-0000-000000000000"));
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "Minutes",
                table: "CourseSlides");

            migrationBuilder.DropColumn(
                name: "Folders",
                table: "Courses");

            migrationBuilder.DropColumn(
                name: "FormatVersion",
                table: "Courses");

            migrationBuilder.DropColumn(
                name: "SlidesCorrectedAt",
                table: "Courses");

            migrationBuilder.DropColumn(
                name: "SlidesVersion",
                table: "Courses");

            migrationBuilder.AddColumn<string>(
                name: "Kind",
                table: "CourseFiles",
                type: "TEXT",
                maxLength: 20,
                nullable: false,
                defaultValue: "");
        }
    }
}
