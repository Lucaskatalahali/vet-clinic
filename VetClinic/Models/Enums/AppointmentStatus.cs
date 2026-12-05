namespace VetClinic.Models.Enums
{
    public enum AppointmentStatus
    {
        Pending = 0,
        Approved = 1,
        Rejected = 2,
        Cancelled = 3, // Cancelled by the owner, by the clinic, or automatically when the pet is archived.
        Completed = 4
    }
}
