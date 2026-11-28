using VetClinic.Models.Enums;

namespace VetClinic.Models
{
    public class Appointment
    {
        public int Id { get; set; }
        public int PetId { get; set; }
        public string VeterinarianId { get; set; } = string.Empty;
        public int ClinicServiceId { get; set; } //Identifies which service from the catalog originated this record.
        public DateTimeOffset CreatedAt { get; set; }
        public DateTimeOffset ScheduledFor { get; set; }
        public decimal PriceAtBooking { get; set; }
        public int DurationMinutes { get; set; }
        public string ServiceNameAtBooking { get; set; } = string.Empty;
        public string? OwnerNote { get; set; }
        public string? ExaminationNote { get; set; }
        public AppointmentStatus Status { get; set; } = AppointmentStatus.Pending;
    }
}
