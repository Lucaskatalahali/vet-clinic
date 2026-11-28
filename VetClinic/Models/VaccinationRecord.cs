namespace VetClinic.Models
{
    public class VaccinationRecord
    {
        public int Id { get; set; }
        public int VaccineId { get; set; }
        public Vaccine Vaccine { get; set; } = null!;
        public int PetId { get; set; }
        public Pet Pet { get; set; } = null!;
        public DateOnly AdministeredOn { get; set; }
        public DateOnly? NextDoseDate { get; set; } // Null when no next dose date has been recorded.
    }
}
