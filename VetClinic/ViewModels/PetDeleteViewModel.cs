namespace VetClinic.ViewModels
{
    public class PetDeleteViewModel
    {
        public int Id { get; init; }
        public string Name { get; init; } = string.Empty;
        public bool HasHistory { get; init; }
    }
}