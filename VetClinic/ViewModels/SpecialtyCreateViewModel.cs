using System.ComponentModel.DataAnnotations;

namespace VetClinic.ViewModels
{
    public class SpecialtyCreateViewModel
    {
        [Required(ErrorMessage = "Specialty name is required.")]
        [StringLength(100, ErrorMessage = "Specialty name cannot be longer than 100 characters")]
        public string Name { get; set; } = string.Empty;
    }
}
