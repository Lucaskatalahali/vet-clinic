namespace VetClinic.Dtos
{
    public record VaccineOptionDto(int Id, string Name);

    public record VaccinationRecordDto(
        int Id,
        int AppointmentId,
        int VaccineId,
        string VaccineName,
        DateOnly AdministeredOn,
        DateOnly? NextDoseDate
    );

    public record VaccinationHistoryDto(
        int PetId,
        string PetName,
        IReadOnlyList<VaccinationRecordDto> Records
    );

    public record VaccinationScheduleItemDto(
    int VaccineId,
    string VaccineName,
    DateOnly LastDoseDate,
    DateOnly NextDoseDate,
    string Status
    );

    public record VaccinationScheduleDto(
        int PetId,
        string PetName,
        IReadOnlyList<VaccinationScheduleItemDto> UpcomingDoses
    );

    public record VaccinationRecordEditDto(
        int Id,
        int AppointmentId,
        string PetName,
        int VaccineId,
        string VaccineName,
        DateOnly AdministeredOn,
        DateOnly? NextDoseDate
    );

    public record UpdateVaccinationRecordDto(
        int VaccineId,
        DateOnly? NextDoseDate
    );

    public record VaccinationOverviewDto(
    VaccinationHistoryDto History,
    VaccinationScheduleDto Schedule
);
}