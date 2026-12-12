using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using VetClinic.Dtos;
using VetClinic.Models;
using VetClinic.Models.Enums;
using VetClinic.Services;
using VetClinic.ViewModels;

namespace VetClinic.Controllers
{
    public class AppointmentsController : Controller
    {
        private readonly AppointmentService _appointmentService;
        private readonly UserManager<User> _userManager;
        private readonly VaccinationService _vaccinationService;

        public AppointmentsController(
            AppointmentService appointmentService,
            UserManager<User> userManager,
            VaccinationService vaccinationService)
        {
            _appointmentService = appointmentService;
            _userManager = userManager;
            _vaccinationService = vaccinationService;
        }

        [HttpGet]
        [Authorize(Roles = "Owner")]
        public async Task<IActionResult> Create()
        {
            // Ownership comes from the signed-in account.
            var ownerId = _userManager.GetUserId(User);

            if (ownerId is null)
            {
                return Challenge();
            }

            var model = new AppointmentCreateViewModel();
            await PopulateOptionsAsync(model, ownerId);

            return View(model);
        }

        [HttpPost]
        [Authorize(Roles = "Owner")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(AppointmentCreateViewModel model)
        {
            var ownerId = _userManager.GetUserId(User);

            if (ownerId is null)
            {
                return Challenge();
            }

            if (ModelState.IsValid)
            {
                // The browser sends a local clock time. Interpret it in the clinic's time zone.
                var localTime = DateTime.SpecifyKind(
                    model.ScheduledFor!.Value,
                    DateTimeKind.Unspecified);

                var scheduledUtc = TimeZoneInfo.ConvertTimeToUtc(
                    localTime,
                    AppointmentService.ClinicTimeZone);

                var dto = new CreateAppointmentDto(
                    PetId: model.PetId!.Value,
                    ClinicServiceId: model.ClinicServiceId!.Value,
                    VeterinarianId: model.VeterinarianId!,
                    ScheduledFor: new DateTimeOffset(scheduledUtc),
                    OwnerNote: model.OwnerNote);

                var (appointmentId, error) = await _appointmentService.CreateAsync(ownerId, dto);

                if (appointmentId.HasValue)
                {
                    TempData["SuccessMessage"] =
                        $"Appointment request #{appointmentId.Value} submitted. It is pending approval.";

                    return RedirectToAction(nameof(MyAppointments));
                }

                ModelState.AddModelError(
                    string.Empty,
                    error ?? "The appointment request could not be submitted.");
            }

            // The POST contains the selected IDs. Reload the options before displaying the form.
            await PopulateOptionsAsync(model, ownerId);
            return View(model);
        }

        [HttpGet]
        [Authorize(Roles = "Owner")]
        public async Task<IActionResult> MyAppointments()
        {
            // Read the owner ID from the signed-in account.
            var ownerId = _userManager.GetUserId(User);

            if (ownerId is null)
            {
                return Challenge();
            }

            var appointments = await _appointmentService.ListForOwnerAsync(ownerId);

            return View(appointments.Select(ToListItemViewModel).ToList());
        }

        [HttpGet]
        [Authorize(Roles = "Owner")]
        public async Task<IActionResult> VeterinariansForService([FromQuery] int clinicServiceId)
        {
            if (clinicServiceId <= 0)
            {
                return BadRequest();
            }

            var veterinarians = await _appointmentService
                .ListVeterinarianOptionsAsync(clinicServiceId);

            // The dropdown only needs each veterinarian's ID and display name.
            return Json(veterinarians.Select(v => new
            {
                value = v.Id,
                text = v.Name
            }));
        }

        [HttpPost]
        [Authorize(Roles = "Owner")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Cancel([FromRoute] int id)
        {
            var ownerId = _userManager.GetUserId(User);

            if (ownerId is null)
            {
                return Challenge();
            }

            var (found, cancelled) = await _appointmentService.CancelForOwnerAsync(id, ownerId);

            if (!found)
            {
                return NotFound();
            }

            if (cancelled)
            {
                TempData["SuccessMessage"] = "Appointment cancelled successfully.";
            }
            else
            {
                TempData["ErrorMessage"] = "This appointment can no longer be cancelled.";
            }

            return RedirectToAction(nameof(MyAppointments));
        }

        private async Task PopulateOptionsAsync(AppointmentCreateViewModel model, string ownerId)
        {
            var pets = await _appointmentService.ListPetOptionsAsync(ownerId);
            model.PetOptions = pets
                .Select(p => new SelectListItem
                {
                    Value = p.Id.ToString(),
                    Text = p.Name
                })
                .ToList();

            var clinicServices = await _appointmentService.ListClinicServiceOptionsAsync();
            model.ClinicServiceOptions = clinicServices
                .Select(s => new SelectListItem
                {
                    Value = s.Id.ToString(),
                    Text = s.Name
                })
                .ToList();

            // On the first visit this list is empty. After a validation error,
            // rebuild it for the service the owner selected.
            if (model.ClinicServiceId is int clinicServiceId)
            {
                var veterinarians = await _appointmentService
                    .ListVeterinarianOptionsAsync(clinicServiceId);

                model.VeterinarianOptions = veterinarians
                    .Select(v => new SelectListItem
                    {
                        Value = v.Id,
                        Text = v.Name
                    })
                    .ToList();
            }
        }

        [HttpGet]
        [Authorize(Roles = "Admin,Veterinarian")]
        public async Task<IActionResult> PendingAppointments()
        {
            var currentUserId = _userManager.GetUserId(User);

            if (currentUserId is null)
            {
                return Challenge();
            }

            var appointments = await _appointmentService.ListForStaffAsync(
                currentUserId,
                User.IsInRole("Admin"),
                AppointmentStatus.Pending);

            return View(appointments.Select(ToListItemViewModel).ToList());
        }

        [HttpPost]
        [Authorize(Roles = "Admin,Veterinarian")]
        [ValidateAntiForgeryToken]
        public Task<IActionResult> Approve([FromRoute] int id)
        {
            return ReviewPendingAsync(id, AppointmentStatus.Approved);
        }

        [HttpPost]
        [Authorize(Roles = "Admin,Veterinarian")]
        [ValidateAntiForgeryToken]
        public Task<IActionResult> Reject([FromRoute] int id)
        {
            return ReviewPendingAsync(id, AppointmentStatus.Rejected);
        }

        private async Task<IActionResult> ReviewPendingAsync(int id, AppointmentStatus decision)
        {
            var currentUserId = _userManager.GetUserId(User);

            if (currentUserId is null)
            {
                return Challenge();
            }

            var (found, updated) = await _appointmentService.ReviewPendingAsync(
                id, currentUserId, User.IsInRole("Admin"), decision);

            if (!found)
            {
                return NotFound();
            }

            if (updated)
            {
                TempData["SuccessMessage"] = decision == AppointmentStatus.Approved
                    ? "Appointment approved."
                    : "Appointment rejected.";
            }
            else
            {
                TempData["ErrorMessage"] = "This appointment is no longer pending.";
            }

            return RedirectToAction(nameof(PendingAppointments));
        }

        [HttpGet]
        [Authorize(Roles = "Admin,Veterinarian,Owner")]
        public async Task<IActionResult> Details([FromRoute] int id)
        {
            var userId = _userManager.GetUserId(User);

            if (userId is null)
            {
                return Challenge();
            }

            var appointment = await _appointmentService.GetDetailsAsync(
                id,
                userId,
                isAdmin: User.IsInRole("Admin"),
                isVeterinarian: User.IsInRole("Veterinarian"),
                isOwner: User.IsInRole("Owner"));

            if (appointment is null)
            {
                return NotFound();
            }

            // Use the same clinic-local time displayed on the appointment lists.
            return View(InClinicTime(appointment));
        }

        [HttpGet]
        [Authorize(Roles = "Veterinarian")]
        public async Task<IActionResult> Complete([FromRoute] int id)
        {
            var veterinarianId = _userManager.GetUserId(User);

            if (veterinarianId is null)
            {
                return Challenge();
            }

            var appointment = await _appointmentService.GetDetailsAsync(
                id, veterinarianId, isAdmin: false, isVeterinarian: true, isOwner: false);

            if (appointment is null)
            {
                return NotFound();
            }

            if (appointment.Status != AppointmentStatus.Approved ||
                appointment.ScheduledFor > DateTimeOffset.UtcNow)
            {
                TempData["ErrorMessage"] =
                    "Only an approved appointment whose start time has been reached can be completed.";

                return RedirectToAction(nameof(Details), new { id });
            }

            var model = new AppointmentCompleteViewModel();
            await PopulateCompletionFormAsync(model, appointment);

            return View(model);
        }

        [HttpPost]
        [Authorize(Roles = "Veterinarian")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Complete(
            [FromRoute] int id,
            AppointmentCompleteViewModel model)
        {
            var veterinarianId = _userManager.GetUserId(User);

            if (veterinarianId is null)
            {
                return Challenge();
            }

            if (ModelState.IsValid)
            {
                var input = new CompleteAppointmentDto(
                    model.ExaminationNote,
                    model.VaccineId,
                    model.NextDoseDate);

                var (found, error) = await _appointmentService.CompleteAsync(
                    id, veterinarianId, input);

                if (!found)
                {
                    return NotFound();
                }

                if (error is null)
                {
                    TempData["SuccessMessage"] = "Appointment completed successfully.";
                    return RedirectToAction(nameof(Details), new { id });
                }

                ModelState.AddModelError(string.Empty, error);
            }

            var appointment = await _appointmentService.GetDetailsAsync(
                id, veterinarianId, isAdmin: false, isVeterinarian: true, isOwner: false);

            if (appointment is null)
            {
                return NotFound();
            }

            if (appointment.Status != AppointmentStatus.Approved ||
                appointment.ScheduledFor > DateTimeOffset.UtcNow)
            {
                TempData["ErrorMessage"] = "This appointment can no longer be completed.";
                return RedirectToAction(nameof(Details), new { id });
            }

            // Keep the submitted values and reload the vaccine options for the form.
            await PopulateCompletionFormAsync(model, appointment);
            return View(model);
        }

        private static AppointmentDetailsDto InClinicTime(AppointmentDetailsDto appointment)
        {
            return appointment with
            {
                ScheduledFor = TimeZoneInfo.ConvertTime(
                    appointment.ScheduledFor, AppointmentService.ClinicTimeZone)
            };
        }

        private static AppointmentListItemViewModel ToListItemViewModel(AppointmentListItemDto dto)
        {
            return new AppointmentListItemViewModel
            {
                Id = dto.Id,
                PetName = dto.PetName,
                VeterinarianName = dto.VeterinarianName,
                ServiceNameAtBooking = dto.ServiceNameAtBooking,
                ScheduledFor = TimeZoneInfo.ConvertTime(
                    dto.ScheduledFor, AppointmentService.ClinicTimeZone),
                Status = dto.Status
            };
        }

        [HttpGet]
        [Authorize(Roles = "Admin,Veterinarian")]
        public async Task<IActionResult> ApprovedAppointments()
        {
            var currentUserId = _userManager.GetUserId(User);

            if (currentUserId is null)
            {
                return Challenge();
            }

            var appointments = await _appointmentService.ListForStaffAsync(
                currentUserId,
                User.IsInRole("Admin"),
                AppointmentStatus.Approved);

            return View(appointments.Select(ToListItemViewModel).ToList());
        }

        private async Task PopulateCompletionFormAsync(
            AppointmentCompleteViewModel model,
            AppointmentDetailsDto appointment)
        {
            model.Appointment = InClinicTime(appointment);

            if (!appointment.RequiresVaccinationRecord)
            {
                return;
            }

            var vaccines = await _vaccinationService.ListVaccineOptionsAsync();

            model.VaccineOptions = vaccines
                .Select(v => new SelectListItem
                {
                    Value = v.Id.ToString(),
                    Text = v.Name
                })
                .ToList();
        }

        // GET: Appointments/History
        [HttpGet]
        [Authorize(Roles = "Admin,Veterinarian")]
        public async Task<IActionResult> History(
            [FromQuery] AppointmentStatus? status = null)
        {
            var currentUserId = _userManager.GetUserId(User);

            if (currentUserId is null)
            {
                return Challenge();
            }

            // Reject invalid status values supplied through the query string.
            if (!ModelState.IsValid ||
                (status.HasValue && !Enum.IsDefined(status.Value)))
            {
                return BadRequest("Invalid appointment status.");
            }

            var appointments = await _appointmentService.ListForStaffAsync(
                currentUserId,
                User.IsInRole("Admin"),
                status);

            // Preserve the selected filter when rendering the page.
            ViewData["SelectedStatus"] = status;

            var model = appointments
                .OrderByDescending(a => a.ScheduledFor)
                .ThenByDescending(a => a.Id)
                .Select(ToListItemViewModel)
                .ToList();

            return View(model);
        }
    }
}