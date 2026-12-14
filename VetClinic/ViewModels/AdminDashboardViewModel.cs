namespace VetClinic.ViewModels
{
    public class AdminDashboardViewModel
    {
        // General clinic statistics.
        public int ActiveVeterinariansCount { get; set; }
        public int ActivePetsCount { get; set; }
        public int ActiveClinicServicesCount { get; set; }

        // Pending appointments awaiting approval or rejection.
        public int PendingAppointmentsCount { get; set; }

        // Daily statistics based on the clinic's local date.
        public int TodayApprovedAppointmentsCount { get; set; }
        public int TodayCompletedAppointmentsCount { get; set; }
    }
}