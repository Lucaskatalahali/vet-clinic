using Microsoft.AspNetCore.Mvc.Rendering;
using System.ComponentModel.DataAnnotations;

namespace VetClinic.ViewModels
{
    public class PetCreateViewModel : IValidatableObject
    {
        [Required(ErrorMessage = "Pet name is required")]
        [StringLength(100, ErrorMessage = "Pet name cannot be longer than 100 characters")]
        [Display(Name = "Pet name")]
        public string Name { get; set; } = string.Empty;

        [Required(ErrorMessage = "Species is required")]
        [Display(Name = "Species")]
        public int? SpeciesId { get; set; }

        public List<SelectListItem> SpeciesOptions { get; set; } = []; //contains the species options that the owner sees

        [MaxLength(100, ErrorMessage = "Breed cannot be longer than 100 characters")]
        public string? Breed { get; set; }

        [Required(ErrorMessage = "Date of birth is required.")]
        [Display(Name = "Date of birth")]
        public DateOnly? BirthDate { get; set; }
        
        [Required(ErrorMessage = "Weight is required")]
        [Display(Name = "Weight (kg)")]
        public decimal? WeightKg { get; set; }

        public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
        {
            var today = DateOnly.FromDateTime(DateTime.Today);

            if(BirthDate.HasValue && BirthDate.Value > today)
            {
                yield return new ValidationResult(
                    "Birth date cannot be in the future.",
                    new[] { nameof(BirthDate) });   
            }

            if(WeightKg.HasValue && WeightKg.Value <= 0)
            {
                yield return new ValidationResult(
                    "Weight must be greater than zero.",
                    new[] {nameof(WeightKg) });
            }
        }
    }
}
