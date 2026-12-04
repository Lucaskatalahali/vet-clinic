using VetClinic.Models;

namespace VetClinic.ViewModels
{
    public class PetDetailsViewModel
    {
        public int Id { get; set; }
        public string Name { get; set; } = string.Empty;
        public string SpeciesName { get; set; } = string.Empty;
        public string? Breed { get; set; }
        public DateOnly BirthDate { get; set; }
        public decimal WeightKg { get; set; }
        //Other things that will be added after
    }
}
