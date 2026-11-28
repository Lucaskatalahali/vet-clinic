namespace VetClinic.Models
{
    public class VeterinarianAvailability
    {
        public int Id { get; set; }
        public string VeterinarianId { get; set; } = string.Empty;
        public DayOfWeek DayOfWeek { get; set; }
        public TimeOnly StartTime { get; set; }
        public TimeOnly EndTime { get; set; }
    }
}
