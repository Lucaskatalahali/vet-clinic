namespace VetClinic.Dtos
{
    public record DashboardClinicServiceDto(
        string Name,
        int DurationMinutes,
        decimal Price
    );

    public record DashboardOpeningHoursDto(
        DayOfWeek DayOfWeek,
        TimeOnly StartTime,
        TimeOnly EndTime
    );
}