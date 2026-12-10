using System.ComponentModel.DataAnnotations;

namespace VetClinic.ViewModels
{
    public class VeterinarianAvailabilityFormViewModel : IValidatableObject
    {
        // Null represents an empty selection. Sunday is a valid value (0).
        [Required(ErrorMessage = "Select a day of the week.")]
        [EnumDataType(typeof(DayOfWeek), ErrorMessage = "Select a valid day of the week.")]
        [Display(Name = "Day of the week")]
        public DayOfWeek? DayOfWeek { get; set; }

        [Required(ErrorMessage = "Start time is required.")]
        [DataType(DataType.Time)]
        [Display(Name = "Start time")]
        public TimeOnly? StartTime { get; set; }

        [Required(ErrorMessage = "End time is required.")]
        [DataType(DataType.Time)]
        [Display(Name = "End time")]
        public TimeOnly? EndTime { get; set; }

        public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
        {
            // Availability belongs to one weekday, so the interval must end on that day.
            if (StartTime is TimeOnly start && EndTime is TimeOnly end && end <= start)
            {
                yield return new ValidationResult(
                    "End time must be later than start time.",
                    [nameof(EndTime)]);
            }
        }
    }
}