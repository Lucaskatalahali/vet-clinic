namespace VetClinic.ViewModels
{
    // Contains only the information required by the vaccine management table.
    public class VaccineListItemViewModel
    {
        public int Id { get; set; }

        public string Name { get; set; } = string.Empty;

        public bool IsActive { get; set; }
    }
}