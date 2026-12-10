using System.ComponentModel.DataAnnotations;

namespace VetClinic.ViewModels
{
    public class ClinicOpeningHoursFormViewModel : IValidatableObject
    {
        // A missing selection must be distinguishable from Sunday (enum value 0).
        [Required(ErrorMessage = "Select a day of the week.")]
        [EnumDataType(typeof(DayOfWeek), ErrorMessage = "Select a valid day of the week.")]
        [Display(Name = "Day of the week")]
        public DayOfWeek? DayOfWeek { get; set; }

        [Required(ErrorMessage = "Opening time is required.")]
        [DataType(DataType.Time)]
        [Display(Name = "Opening time")]
        public TimeOnly? StartTime { get; set; }

        [Required(ErrorMessage = "Closing time is required.")]
        [DataType(DataType.Time)]
        [Display(Name = "Closing time")]
        public TimeOnly? EndTime { get; set; }

        public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
        {
            // Required handles missing times. Compare them only when both are present.
            if (StartTime is TimeOnly start && EndTime is TimeOnly end && end <= start)
            {
                yield return new ValidationResult(
                    "Closing time must be later than opening time.",
                    [nameof(EndTime)]);
            }
        }
    }
}