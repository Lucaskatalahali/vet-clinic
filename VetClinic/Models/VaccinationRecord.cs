namespace VetClinic.Models
{
    public class VaccinationRecord
    {
        public int Id { get; set; }

        // The appointment identifies the pet and the responsible veterinarian.
        public int AppointmentId { get; set; }
        public Appointment Appointment { get; set; } = null!;

        public int VaccineId { get; set; }
        public Vaccine Vaccine { get; set; } = null!;

        // The actual administration date may differ from the scheduled date.
        public DateOnly AdministeredOn { get; set; }

        // A planned date for the next dose. Booking it is a separate action.
        public DateOnly? NextDoseDate { get; set; }
    }
}