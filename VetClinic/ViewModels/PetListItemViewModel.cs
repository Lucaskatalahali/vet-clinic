namespace VetClinic.ViewModels
{
    public class PetListItemViewModel
    {
        public int Id { get; set; }
        public string Name { get; set; } = string.Empty;
        public string SpeciesName { get; set; } = string.Empty;
        public string? Breed { get; set; }
    }
}
