using Microsoft.EntityFrameworkCore;
using VetClinic.Data;
using VetClinic.Dtos;
using VetClinic.Models.Enums;

namespace VetClinic.Services
{
    public class ReportService
    {
        private readonly AppDbContext _dbContext;

        public ReportService(AppDbContext dbContext)
        {
            _dbContext = dbContext;
        }

        public async Task<RevenueReportDto> GetRevenueAsync(
            DateOnly? startDate,
            DateOnly? endDate)
        {
            var clinicTimeZone = AppointmentService.ClinicTimeZone;

            // Only completed appointments contribute to clinic revenue.
            var query = _dbContext.Appointments
                .Where(a => a.Status == AppointmentStatus.Completed);

            if (startDate.HasValue)
            {
                // Convert the beginning of the clinic's local day to UTC.
                var startUtc = TimeZoneInfo.ConvertTimeToUtc(
                    startDate.Value.ToDateTime(TimeOnly.MinValue),
                    clinicTimeZone);

                query = query.Where(a => a.ScheduledFor >= startUtc);
            }

            if (endDate.HasValue && endDate.Value < DateOnly.MaxValue)
            {
                // Use the next day's midnight to include the entire end date.
                var endUtc = TimeZoneInfo.ConvertTimeToUtc(
                    endDate.Value.AddDays(1).ToDateTime(TimeOnly.MinValue),
                    clinicTimeZone);

                query = query.Where(a => a.ScheduledFor < endUtc);
            }

            // Group by service ID to keep each service in a single report row.
            var services = await (
                from appointment in query
                join service in _dbContext.ClinicServices
                    on appointment.ClinicServiceId equals service.Id
                group appointment by new
                {
                    service.Id,
                    service.Name
                }
                into serviceGroup
                orderby serviceGroup.Sum(a => a.PriceAtBooking) descending
                select new ServiceRevenueDto(
                    serviceGroup.Key.Id,
                    serviceGroup.Key.Name,
                    serviceGroup.Count(),
                    serviceGroup.Sum(a => a.PriceAtBooking)
                ))
                .ToListAsync();

            // Calculate the overall totals from the aggregated results.
            return new RevenueReportDto(
                startDate,
                endDate,
                services.Sum(s => s.CompletedAppointments),
                services.Sum(s => s.TotalRevenue),
                services);
        }
    }
}