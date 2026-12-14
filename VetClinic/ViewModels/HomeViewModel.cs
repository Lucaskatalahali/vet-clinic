using VetClinic.Dtos;

namespace VetClinic.ViewModels
{
    public class HomeViewModel
    {
        public IReadOnlyList<DashboardClinicServiceDto> ClinicServices
        { get; set; } = [];

        public IReadOnlyList<DashboardOpeningHoursDto> OpeningHours
        { get; set; } = [];

        // The appointments displayed depend on the authenticated user's role.
        public IReadOnlyList<AppointmentListItemDto> Appointments
        { get; set; } = [];

        // Administrative statistics are loaded exclusively for administrators.
        public AdminDashboardViewModel? AdminDashboard { get; set; }
    }
}