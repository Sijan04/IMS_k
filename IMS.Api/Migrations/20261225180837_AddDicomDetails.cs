// AI-generated: written/changed with Claude (Anthropic), incl. the DICOM support. Not part of the CI7250 coursework submission.
using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace IMS.Api.Migrations
{
    /// <inheritdoc />
    public partial class AddDicomDetails : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "BodyPart",
                table: "Images",
                type: "nvarchar(64)",
                maxLength: 64,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "DicomModality",
                table: "Images",
                type: "nvarchar(16)",
                maxLength: 16,
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "IsDicom",
                table: "Images",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<int>(
                name: "PixelHeight",
                table: "Images",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "PixelWidth",
                table: "Images",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "PreviewFileName",
                table: "Images",
                type: "nvarchar(255)",
                maxLength: 255,
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "StudyDate",
                table: "Images",
                type: "datetime2",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "StudyDescription",
                table: "Images",
                type: "nvarchar(128)",
                maxLength: 128,
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "BodyPart",
                table: "Images");

            migrationBuilder.DropColumn(
                name: "DicomModality",
                table: "Images");

            migrationBuilder.DropColumn(
                name: "IsDicom",
                table: "Images");

            migrationBuilder.DropColumn(
                name: "PixelHeight",
                table: "Images");

            migrationBuilder.DropColumn(
                name: "PixelWidth",
                table: "Images");

            migrationBuilder.DropColumn(
                name: "PreviewFileName",
                table: "Images");

            migrationBuilder.DropColumn(
                name: "StudyDate",
                table: "Images");

            migrationBuilder.DropColumn(
                name: "StudyDescription",
                table: "Images");
        }
    }
}
