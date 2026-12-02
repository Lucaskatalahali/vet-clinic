using System.ComponentModel.DataAnnotations;

namespace VetClinic.ViewModels
{
    public class SpeciesEditViewModel
    {
        [Required(ErrorMessage = "Species is required")]
        [MaxLength(100, ErrorMessage = "Species name cannot be longer than 100 characters")]
        public string Name { get; set; } = string.Empty;
        public bool IsActive { get; set; } = true;
    }
}
