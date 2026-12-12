using VetClinic.Models.Enums;

namespace VetClinic.Dtos
{
    // The service uses the authenticated owner's ID to verify ownership of the pet.
    public record CreateAppointmentDto(
        int PetId,
        int ClinicServiceId,
        string VeterinarianId,
        DateTimeOffset ScheduledFor,
        string? OwnerNote = null
    );

    public record AppointmentPetOptionDto(int Id, string Name);

    public record AppointmentVeterinarianOptionDto(string Id, string Name);

    public record AppointmentListItemDto(
        int Id,
        string PetName,
        string VeterinarianName,
        string ServiceNameAtBooking,
        DateTimeOffset ScheduledFor,
        AppointmentStatus Status
    );

    public record AppointmentDetailsDto(
        int Id,
        string PetName,
        string VeterinarianId,
        string VeterinarianName,
        string ServiceNameAtBooking,
        DateTimeOffset ScheduledFor,
        int DurationMinutes,
        decimal PriceAtBooking,
        AppointmentStatus Status,
        string? OwnerNote,
        string? ExaminationNote,
        bool RequiresVaccinationRecord,
        IReadOnlyList<VaccinationRecordDto> VaccinationRecords
    );

    public record CompleteAppointmentDto(
    string? ExaminationNote,
    int? VaccineId,
    DateOnly? NextDoseDate
    );
}