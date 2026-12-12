using System.ComponentModel.DataAnnotations;

namespace VetClinic.ViewModels
{
    public class VaccineCreateViewModel
    {
        // Keep the form limit aligned with the Vaccine.Name database column.
        [Required(ErrorMessage = "Vaccine name is required.")]
        [StringLength(100, ErrorMessage = "Vaccine name cannot be longer than 100 characters.")]
        [Display(Name = "Vaccine name")]
        public string Name { get; set; } = string.Empty;
    }
}