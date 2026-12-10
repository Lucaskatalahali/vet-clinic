namespace VetClinic.Dtos
{
    public record VeterinarianAvailabilityDto(
        int Id,
        DayOfWeek DayOfWeek,
        TimeOnly StartTime,
        TimeOnly EndTime);

    public record SaveVeterinarianAvailabilityDto(
        DayOfWeek DayOfWeek,
        TimeOnly StartTime,
        TimeOnly EndTime);
}