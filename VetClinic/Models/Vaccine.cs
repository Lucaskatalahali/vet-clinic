namespace VetClinic.Models
{
    public class Vaccine
    {
        public int Id { get; set; }
        public string Name { get; set; } = string.Empty;
        public bool IsActive { get; set; } = true; // Indicates if the vaccine is currently in use
                                                   // or has been discontinued
    }
}