namespace VetClinic.Models.Enums
{
    public enum AppointmentStatus
    {
        Pending = 0,
        Approved = 1,
        Rejected = 2,
        Cancelled = 3, // Cancelled by the client or optionally by the clinic too
        Completed = 4
    }
}
