using Microsoft.AspNetCore.Mvc.Rendering;
using System.ComponentModel.DataAnnotations;

namespace VetClinic.ViewModels
{
    public class VaccinationRecordCreateViewModel : IValidatableObject
    {
        [Required(ErrorMessage = "Select a vaccine.")]
        [Display(Name = "Vaccine")]
        public int? VaccineId { get; set; }

        [Required(ErrorMessage = "Enter the date the vaccine was administered.")]
        [DataType(DataType.Date)]
        [Display(Name = "Administration date")]
        public DateOnly? AdministeredOn { get; set; }

        [DataType(DataType.Date)]
        [Display(Name = "Next dose date (optional)")]
        public DateOnly? NextDoseDate { get; set; }

        // The dropdown shows active vaccines from the catalog.
        public List<SelectListItem> VaccineOptions { get; set; } = [];

        public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
        {
            // A next dose is optional, but its date must follow the recorded dose.
            if (AdministeredOn is DateOnly administeredOn &&
                NextDoseDate is DateOnly nextDoseDate &&
                nextDoseDate <= administeredOn)
            {
                yield return new ValidationResult(
                    "The next dose date must be after the administration date.",
                    [nameof(NextDoseDate)]);
            }
        }
    }
}