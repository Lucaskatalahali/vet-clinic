using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace VetClinic.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddIsActiveToClinicServices : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "CK_ClinicService_DurationMinutes_Positive",
                table: "ClinicServices");

            migrationBuilder.AddColumn<bool>(
                name: "IsActive",
                table: "ClinicServices",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddCheckConstraint(
                name: "CK_ClinicService_DurationMinutes_Range",
                table: "ClinicServices",
                sql: "\"DurationMinutes\" BETWEEN 1 AND 1440");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "CK_ClinicService_DurationMinutes_Range",
                table: "ClinicServices");

            migrationBuilder.DropColumn(
                name: "IsActive",
                table: "ClinicServices");

            migrationBuilder.AddCheckConstraint(
                name: "CK_ClinicService_DurationMinutes_Positive",
                table: "ClinicServices",
                sql: "\"DurationMinutes\" > 0");
        }
    }
}
