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

    // General clinic statistics and appointment counts for the current clinic day.
    public record AdminDashboardStatsDto(
        int ActiveVeterinariansCount,
        int ActivePetsCount,
        int ActiveClinicServicesCount,
        int TodayApprovedAppointmentsCount,
        int TodayCompletedAppointmentsCount
    );
}