using Microsoft.EntityFrameworkCore;
using VetClinic.Data;
using VetClinic.Dtos;
using VetClinic.Models.Enums;

namespace VetClinic.Services
{
    public class DashboardService
    {
        private readonly AppDbContext _dbContext;

        public DashboardService(AppDbContext dbContext)
        {
            _dbContext = dbContext;
        }

        public async Task<IReadOnlyList<DashboardClinicServiceDto>>
            ListActiveServicesAsync()
        {
            // Visitors should only see services currently offered by the clinic.
            return await _dbContext.ClinicServices
                .Where(s => s.IsActive)
                .OrderBy(s => s.Name)
                .Select(s => new DashboardClinicServiceDto(
                    s.Name,
                    s.DurationMinutes,
                    s.Price))
                .ToListAsync();
        }

        public async Task<IReadOnlyList<DashboardOpeningHoursDto>>
            ListOpeningHoursAsync()
        {
            var openingHours = await _dbContext.ClinicOpeningHours
                .Select(h => new DashboardOpeningHoursDto(
                    h.DayOfWeek,
                    h.StartTime,
                    h.EndTime))
                .ToListAsync();

            // Display the week from Monday to Sunday.
            // Multiple opening intervals on the same day are supported.
            return openingHours
                .OrderBy(h => h.DayOfWeek == DayOfWeek.Sunday
                    ? 7
                    : (int)h.DayOfWeek)
                .ThenBy(h => h.StartTime)
                .ToList();
        }

        public async Task<AdminDashboardStatsDto> GetAdminStatsAsync()
        {
            var clinicTimeZone = AppointmentService.ClinicTimeZone;

            // Determine today's date according to the clinic's local time.
            var clinicNow = TimeZoneInfo.ConvertTime(
                DateTimeOffset.UtcNow,
                clinicTimeZone);

            var today = clinicNow.Date;

            // Appointments are stored in UTC, so convert both local
            // day boundaries before querying the database.
            var dayStartUtc = new DateTimeOffset(
                TimeZoneInfo.ConvertTimeToUtc(today, clinicTimeZone));

            var dayEndUtc = new DateTimeOffset(
                TimeZoneInfo.ConvertTimeToUtc(
                    today.AddDays(1),
                    clinicTimeZone));

            var activeVeterinariansCount = await _dbContext.Veterinarians
                .CountAsync(v => v.IsActive);

            // Archived pets remain in the database for historical purposes.
            var activePetsCount = await _dbContext.Pets
                .CountAsync(p => p.ArchivedAt == null);

            var activeClinicServicesCount = await _dbContext.ClinicServices
                .CountAsync(s => s.IsActive);

            // Retrieve both daily appointment counts in a single query.
            var appointmentStats = await _dbContext.Appointments
                .Where(a => a.ScheduledFor >= dayStartUtc &&
                            a.ScheduledFor < dayEndUtc)
                .GroupBy(a => 1)
                .Select(group => new
                {
                    ApprovedCount = group.Count(a =>
                        a.Status == AppointmentStatus.Approved),

                    CompletedCount = group.Count(a =>
                        a.Status == AppointmentStatus.Completed)
                })
                .SingleOrDefaultAsync();

            return new AdminDashboardStatsDto(
                activeVeterinariansCount,
                activePetsCount,
                activeClinicServicesCount,
                appointmentStats?.ApprovedCount ?? 0,
                appointmentStats?.CompletedCount ?? 0);
        }
    }
}