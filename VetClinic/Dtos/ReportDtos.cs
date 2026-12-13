namespace VetClinic.Dtos
{
    public record ServiceRevenueDto(
        int ClinicServiceId,
        string ServiceName,
        int CompletedAppointments,
        decimal TotalRevenue
    );

    public record RevenueReportDto(
        DateOnly? StartDate,
        DateOnly? EndDate,
        int TotalAppointments,
        decimal TotalRevenue,
        IReadOnlyList<ServiceRevenueDto> Services
    );
}