using System.ComponentModel.DataAnnotations;

namespace VetClinic.ViewModels
{
    public class SpeciesCreateViewModel
    {
        [Required(ErrorMessage = "Species is required")]
        [StringLength(100, ErrorMessage = "Species name cannot be longer than 100 characters")]
        [Display(Name = "Species name")]
        public string Name { get; set; } = string.Empty;
    }
}
