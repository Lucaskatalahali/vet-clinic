using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using System.Diagnostics;
using VetClinic.Models;
using VetClinic.Models.Enums;
using VetClinic.Services;
using VetClinic.ViewModels;

namespace VetClinic.Controllers
{
    public class HomeController : Controller
    {
        private readonly DashboardService _dashboardService;
        private readonly AppointmentService _appointmentService;
        private readonly UserManager<User> _userManager;

        public HomeController(
            DashboardService dashboardService,
            AppointmentService appointmentService,
            UserManager<User> userManager)
        {
            _dashboardService = dashboardService;
            _appointmentService = appointmentService;
            _userManager = userManager;
        }

        [HttpGet]
        public async Task<IActionResult> Index()
        {
            var model = new HomeViewModel();

            // Visitors can explore the clinic before creating an account.
            if (User.Identity?.IsAuthenticated != true)
            {
                model.ClinicServices =
                    await _dashboardService.ListActiveServicesAsync();

                model.OpeningHours =
                    await _dashboardService.ListOpeningHoursAsync();

                return View(model);
            }

            var userId = _userManager.GetUserId(User);

            if (userId is null)
            {
                return Challenge();
            }

            var now = DateTimeOffset.UtcNow;
            var clinicTimeZone = AppointmentService.ClinicTimeZone;

            if (User.IsInRole("Admin"))
            {
                // Administrators can review requests across all veterinarians.
                var appointments = await _appointmentService.ListForStaffAsync(
                    userId,
                    isAdmin: true,
                    status: AppointmentStatus.Pending);

                var stats = await _dashboardService.GetAdminStatsAsync();

                model.AdminDashboard = new AdminDashboardViewModel
                {
                    ActiveVeterinariansCount =
                        stats.ActiveVeterinariansCount,

                    ActivePetsCount =
                        stats.ActivePetsCount,

                    ActiveClinicServicesCount =
                        stats.ActiveClinicServicesCount,

                    // Count all pending requests before limiting the preview.
                    PendingAppointmentsCount =
                        appointments.Count,

                    TodayApprovedAppointmentsCount =
                        stats.TodayApprovedAppointmentsCount,

                    TodayCompletedAppointmentsCount =
                        stats.TodayCompletedAppointmentsCount
                };

                // Display only the first five pending requests on the dashboard.
                model.Appointments = appointments
                    .Take(5)
                    .ToList();
            }
            else if (User.IsInRole("Veterinarian"))
            {
                var appointments = await _appointmentService.ListForStaffAsync(
                    userId,
                    isAdmin: false,
                    status: AppointmentStatus.Approved);

                // Determine today's appointments using the clinic's local date.
                var today = TimeZoneInfo.ConvertTime(
                    now, clinicTimeZone).Date;

                model.Appointments = appointments
                    .Where(a => TimeZoneInfo.ConvertTime(
                        a.ScheduledFor, clinicTimeZone).Date == today)
                    .OrderBy(a => a.ScheduledFor)
                    .ToList();
            }
            else if (User.IsInRole("Owner"))
            {
                var appointments =
                    await _appointmentService.ListForOwnerAsync(userId);

                // Only upcoming, non-cancelled bookings belong on the dashboard.
                model.Appointments = appointments
                    .Where(a => a.ScheduledFor > now &&
                        (a.Status == AppointmentStatus.Pending ||
                         a.Status == AppointmentStatus.Approved))
                    .OrderBy(a => a.ScheduledFor)
                    .Take(5)
                    .ToList();
            }

            // Convert stored UTC timestamps to the clinic's local time.
            model.Appointments = model.Appointments
                .Select(a => a with
                {
                    ScheduledFor = TimeZoneInfo.ConvertTime(
                        a.ScheduledFor, clinicTimeZone)
                })
                .ToList();

            return View(model);
        }

        public IActionResult Privacy()
        {
            return View();
        }

        [ResponseCache(
            Duration = 0,
            Location = ResponseCacheLocation.None,
            NoStore = true)]
        public IActionResult Error()
        {
            return View(new ErrorViewModel
            {
                RequestId = Activity.Current?.Id ??
                            HttpContext.TraceIdentifier
            });
        }
    }
}