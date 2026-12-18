namespace VetClinic.ViewModels
{
    // Shared by the opening hours list and deletion confirmation views.
    public class ClinicOpeningHoursListItemViewModel
    {
        public int Id { get; set; }

        public DayOfWeek DayOfWeek { get; set; }

        public TimeOnly StartTime { get; set; }

        public TimeOnly EndTime { get; set; }
    }
}