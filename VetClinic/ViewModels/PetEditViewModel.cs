using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.ModelBinding;

namespace VetClinic.ViewModels
{
    public class PetEditViewModel : IValidatableObject
    {
        [Required(ErrorMessage = "Pet name is required.")]
        [StringLength(100, ErrorMessage = "Pet name cannot be longer than 100 characters.")]
        [Display(Name = "Pet name")]
        public string Name { get; set; } = string.Empty;

        [BindNever]
        [Display(Name = "Species")]
        public string? SpeciesName { get; set; }

        [StringLength(100, ErrorMessage = "Breed cannot be longer than 100 characters.")]
        public string? Breed { get; set; }

        [Required(ErrorMessage = "Date of birth is required.")]
        [DataType(DataType.Date)]
        [Display(Name = "Date of birth")]
        public DateOnly? BirthDate { get; set; }

        [Required(ErrorMessage = "Weight is required.")]
        [Display(Name = "Weight (kg)")]
        public decimal? WeightKg { get; set; }

        public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
        {
            if (BirthDate is DateOnly birthDate && birthDate > DateOnly.FromDateTime(DateTime.Today))
            {
                yield return new ValidationResult(
                    "Date of birth cannot be in the future.",
                    [nameof(BirthDate)]);
            }

            if (WeightKg is <= 0)
            {
                yield return new ValidationResult(
                    "Weight must be greater than zero.",
                    [nameof(WeightKg)]);
            }
        }
    }
}   