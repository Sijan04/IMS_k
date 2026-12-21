using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace IMS.Api.Migrations
{
    /// <inheritdoc />
    public partial class AddDiagnosticsAccountsDiseases : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Images_ImageType_Disease",
                table: "Images");

            migrationBuilder.AddColumn<int>(
                name: "DiseaseId",
                table: "Images",
                type: "int",
                nullable: false,
                defaultValue: 8);   // "Other / undiagnosed" until the data step below runs

            migrationBuilder.CreateTable(
                name: "Accounts",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Username = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    PasswordHash = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    Role = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    StaffId = table.Column<int>(type: "int", nullable: true),
                    PatientId = table.Column<int>(type: "int", nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    LastLoginAt = table.Column<DateTime>(type: "datetime2", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Accounts", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Accounts_Patients_PatientId",
                        column: x => x.PatientId,
                        principalTable: "Patients",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_Accounts_Staff_StaffId",
                        column: x => x.StaffId,
                        principalTable: "Staff",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "AuditLogs",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Time = table.Column<DateTime>(type: "datetime2", nullable: false),
                    Username = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    Role = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: true),
                    Client = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    Method = table.Column<string>(type: "nvarchar(10)", maxLength: 10, nullable: false),
                    Path = table.Column<string>(type: "nvarchar(400)", maxLength: 400, nullable: false),
                    StatusCode = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AuditLogs", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "DiagnosticReports",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    PatientId = table.Column<int>(type: "int", nullable: false),
                    ImageId = table.Column<int>(type: "int", nullable: true),
                    AuthorStaffId = table.Column<int>(type: "int", nullable: false),
                    Findings = table.Column<string>(type: "nvarchar(4000)", maxLength: 4000, nullable: false),
                    Conclusion = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: false),
                    Status = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    ConfirmedByStaffId = table.Column<int>(type: "int", nullable: true),
                    ConfirmedAt = table.Column<DateTime>(type: "datetime2", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_DiagnosticReports", x => x.Id);
                    table.ForeignKey(
                        name: "FK_DiagnosticReports_Images_ImageId",
                        column: x => x.ImageId,
                        principalTable: "Images",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_DiagnosticReports_Patients_PatientId",
                        column: x => x.PatientId,
                        principalTable: "Patients",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_DiagnosticReports_Staff_AuthorStaffId",
                        column: x => x.AuthorStaffId,
                        principalTable: "Staff",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_DiagnosticReports_Staff_ConfirmedByStaffId",
                        column: x => x.ConfirmedByStaffId,
                        principalTable: "Staff",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateTable(
                name: "Diseases",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Name = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    Description = table.Column<string>(type: "nvarchar(250)", maxLength: 250, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Diseases", x => x.Id);
                });

            migrationBuilder.InsertData(
                table: "Diseases",
                columns: new[] { "Id", "Description", "Name" },
                values: new object[,]
                {
                    { 1, "Malignant tumour of the lung", "Lung cancer" },
                    { 2, "Malignant tumour of the brain", "Brain cancer" },
                    { 3, null, "Breast cancer" },
                    { 4, null, "Pneumonia" },
                    { 5, null, "Tuberculosis" },
                    { 6, null, "Stroke" },
                    { 7, null, "Fracture" },
                    { 8, null, "Other / undiagnosed" }
                });

            // Data step: move existing free-text diseases onto the new list, then drop the old text column.
            migrationBuilder.Sql(@"
                INSERT INTO Diseases (Name)
                SELECT DISTINCT LTRIM(RTRIM(Disease)) FROM Images
                WHERE LTRIM(RTRIM(Disease)) <> '' AND LTRIM(RTRIM(Disease)) NOT IN (SELECT Name FROM Diseases);
                UPDATE i SET i.DiseaseId = d.Id
                FROM Images i JOIN Diseases d ON d.Name = LTRIM(RTRIM(i.Disease));");

            migrationBuilder.DropColumn(
                name: "Disease",
                table: "Images");

            migrationBuilder.CreateIndex(
                name: "IX_Images_DiseaseId",
                table: "Images",
                column: "DiseaseId");

            migrationBuilder.CreateIndex(
                name: "IX_Images_ImageType",
                table: "Images",
                column: "ImageType");

            migrationBuilder.CreateIndex(
                name: "IX_Accounts_PatientId",
                table: "Accounts",
                column: "PatientId");

            migrationBuilder.CreateIndex(
                name: "IX_Accounts_StaffId",
                table: "Accounts",
                column: "StaffId");

            migrationBuilder.CreateIndex(
                name: "IX_Accounts_Username",
                table: "Accounts",
                column: "Username",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_AuditLogs_Time",
                table: "AuditLogs",
                column: "Time");

            migrationBuilder.CreateIndex(
                name: "IX_DiagnosticReports_AuthorStaffId",
                table: "DiagnosticReports",
                column: "AuthorStaffId");

            migrationBuilder.CreateIndex(
                name: "IX_DiagnosticReports_ConfirmedByStaffId",
                table: "DiagnosticReports",
                column: "ConfirmedByStaffId");

            migrationBuilder.CreateIndex(
                name: "IX_DiagnosticReports_ImageId",
                table: "DiagnosticReports",
                column: "ImageId");

            migrationBuilder.CreateIndex(
                name: "IX_DiagnosticReports_PatientId",
                table: "DiagnosticReports",
                column: "PatientId");

            migrationBuilder.CreateIndex(
                name: "IX_Diseases_Name",
                table: "Diseases",
                column: "Name",
                unique: true);

            migrationBuilder.AddForeignKey(
                name: "FK_Images_Diseases_DiseaseId",
                table: "Images",
                column: "DiseaseId",
                principalTable: "Diseases",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Images_Diseases_DiseaseId",
                table: "Images");

            migrationBuilder.DropTable(
                name: "Accounts");

            migrationBuilder.DropTable(
                name: "AuditLogs");

            migrationBuilder.DropTable(
                name: "DiagnosticReports");

            migrationBuilder.DropTable(
                name: "Diseases");

            migrationBuilder.DropIndex(
                name: "IX_Images_DiseaseId",
                table: "Images");

            migrationBuilder.DropIndex(
                name: "IX_Images_ImageType",
                table: "Images");

            migrationBuilder.DropColumn(
                name: "DiseaseId",
                table: "Images");

            migrationBuilder.AddColumn<string>(
                name: "Disease",
                table: "Images",
                type: "nvarchar(100)",
                maxLength: 100,
                nullable: false,
                defaultValue: "");

            migrationBuilder.CreateIndex(
                name: "IX_Images_ImageType_Disease",
                table: "Images",
                columns: new[] { "ImageType", "Disease" });
        }
    }
}
