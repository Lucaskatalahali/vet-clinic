using VetClinic.Models.Enums;

namespace VetClinic.ViewModels
{
    public class AppointmentListItemViewModel
    {
        public int Id { get; set; }
        public string PetName { get; set; } = string.Empty;
        public string VeterinarianName { get; set; } = string.Empty;
        public string ServiceNameAtBooking { get; set; } = string.Empty;

        // Display the appointment in the same time zone the owner used when booking.
        public DateTimeOffset ScheduledFor { get; set; }
        public AppointmentStatus Status { get; set; }
    }
}