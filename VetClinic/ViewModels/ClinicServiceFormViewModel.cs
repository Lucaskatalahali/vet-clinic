using System.ComponentModel.DataAnnotations;

namespace VetClinic.ViewModels
{
    public class ClinicServiceFormViewModel : IValidatableObject
    {
        [Required(ErrorMessage = "Service name is required.")]
        [StringLength(100, ErrorMessage = "Service name cannot be longer than 100 characters.")]
        [Display(Name = "Service name")]
        public string Name { get; set; } = string.Empty;

        [Required(ErrorMessage = "Duration is required.")]
        [Range(1, 1440, ErrorMessage = "Duration must be between 1 and 1440 minutes.")]
        [Display(Name = "Duration (minutes)")]
        public int? DurationMinutes { get; set; }

        [Required(ErrorMessage = "Price is required.")]
        [Display(Name = "Price (TRY)")]
        public decimal? Price { get; set; } // Nullable because the clinic service can be free of charge.
        [Display(Name = "Record the administered vaccine when completing an appointment")]
        public bool RequiresVaccinationRecord { get; set; }

        [Display(Name = "Available for new appointments")]
        public bool IsActive { get; set; }

        public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
        {
            if (Price is not decimal price)
            {
                yield break; // Required handles an empty price.
            }

            if (price < 0m || price > 99_999_999.99m)
            {
                yield return new ValidationResult(
                    "Price must be between 0 and 99,999,999.99.",
                    [nameof(Price)]);
            }
            else if (decimal.Round(price, 2) != price)
            {
                yield return new ValidationResult(
                    "Price can have at most two decimal places.",
                    [nameof(Price)]);
            }
        }
    }

}
