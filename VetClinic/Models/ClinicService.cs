
namespace VetClinic.Models
{
    public class ClinicService
    {
        public int Id { get; set; }
        public string Name { get; set; } = string.Empty;
        public int DurationMinutes { get; set; }
        public decimal Price { get; set; }
        public bool IsActive { get; set; } = true;
        // The veterinarian must record the administered vaccine when completing this service.
        public bool RequiresVaccinationRecord { get; set; }
    }
}
