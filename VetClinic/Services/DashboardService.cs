using Microsoft.EntityFrameworkCore;
using VetClinic.Data;
using VetClinic.Dtos;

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
    }
}