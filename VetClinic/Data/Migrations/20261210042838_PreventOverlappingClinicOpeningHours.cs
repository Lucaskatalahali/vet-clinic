using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace VetClinic.Data.Migrations
{
    /// <inheritdoc />
    public partial class PreventOverlappingClinicOpeningHours : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // The exclusion constraint uses GiST to compare weekday values for equality.
            migrationBuilder.Sql("""
                CREATE EXTENSION IF NOT EXISTS btree_gist;
                """);

            // Use the same reference date for every interval so only the hours are compared.
            // The exclusive end allows adjacent intervals, such as 09:00–12:00 and 12:00–14:00.
            migrationBuilder.Sql("""
                ALTER TABLE "ClinicOpeningHours"
                ADD CONSTRAINT "EX_ClinicOpeningHours_NoOverlap"
                EXCLUDE USING gist (
                    "DayOfWeek" WITH =,
                    tsrange(
                        DATE '2000-01-01' + "StartTime",
                        DATE '2000-01-01' + "EndTime",
                        '[)'
                    ) WITH &&
                );
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            // Other database objects may also use the btree_gist extension.
            migrationBuilder.Sql("""
                ALTER TABLE "ClinicOpeningHours"
                DROP CONSTRAINT "EX_ClinicOpeningHours_NoOverlap";
                """);
        }
    }
}
