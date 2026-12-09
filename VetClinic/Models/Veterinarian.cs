namespace VetClinic.Models
{
    public class Veterinarian
    {
        public string Id { get; set; } = string.Empty; // This will be the same as the User Id from Identity
        public User User { get; set; } = null!;
        public string LicenseNumber { get; set; } = string.Empty; //Unique professional identifier
        public ICollection<Specialty> Specialties { get; set; } = [];
        public ICollection<ClinicService> ClinicServices { get; set; } = [];
        public bool IsActive { get; set; } = true;
    }
}
