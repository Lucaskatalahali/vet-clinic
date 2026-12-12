using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace VetClinic.Data.Migrations
{
    /// <inheritdoc />
    public partial class SetVaccinationRecordAppointmentForeignKey : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_VaccinationRecords_Pets_PetId",
                table: "VaccinationRecords");

            migrationBuilder.RenameColumn(
                name: "PetId",
                table: "VaccinationRecords",
                newName: "AppointmentId");

            migrationBuilder.RenameIndex(
                name: "IX_VaccinationRecords_PetId",
                table: "VaccinationRecords",
                newName: "IX_VaccinationRecords_AppointmentId");

            migrationBuilder.AddForeignKey(
                name: "FK_VaccinationRecords_Appointments_AppointmentId",
                table: "VaccinationRecords",
                column: "AppointmentId",
                principalTable: "Appointments",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_VaccinationRecords_Appointments_AppointmentId",
                table: "VaccinationRecords");

            migrationBuilder.RenameColumn(
                name: "AppointmentId",
                table: "VaccinationRecords",
                newName: "PetId");

            migrationBuilder.RenameIndex(
                name: "IX_VaccinationRecords_AppointmentId",
                table: "VaccinationRecords",
                newName: "IX_VaccinationRecords_PetId");

            migrationBuilder.AddForeignKey(
                name: "FK_VaccinationRecords_Pets_PetId",
                table: "VaccinationRecords",
                column: "PetId",
                principalTable: "Pets",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }
    }
}
