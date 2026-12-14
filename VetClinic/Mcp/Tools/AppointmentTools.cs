using Microsoft.AspNetCore.Identity;
using ModelContextProtocol;
using ModelContextProtocol.Server;
using System.ComponentModel;
using System.Security.Claims;
using VetClinic.Dtos;
using VetClinic.Models;
using VetClinic.Services;

namespace VetClinic.Mcp.Tools
{
    [McpServerToolType]
    public class AppointmentTools
    {
        private readonly AppointmentService _appointmentService;
        private readonly UserManager<User> _userManager;

        public AppointmentTools(
            AppointmentService appointmentService,
            UserManager<User> userManager)
        {
            _appointmentService = appointmentService;
            _userManager = userManager;
        }

        [McpServerTool(
            Name = "get_available_slots",
            ReadOnly = true,
            UseStructuredContent = true)]
        [Description(
            "Returns available appointment times for one of the authenticated " +
            "owner's pets, a clinic service and a specific date. " +
            "Optionally filters by veterinarian. " +
            "All times are returned in the clinic's local time zone. " +
            "This tool does not create an appointment.")]
        public async Task<AvailableSlotsDto> GetAvailableSlotsAsync(
            ClaimsPrincipal user,

            [Description("Name of the owner's pet.")]
            string petName,

            [Description("Name of the clinic service.")]
            string serviceName,

            [Description("Requested appointment date in YYYY-MM-DD format.")]
            DateOnly date,

            [Description("Optional name of a preferred veterinarian.")]
            string? veterinarianName = null,

            [Description("Pet ID when multiple pets share the same name.")]
            int? petId = null,

            [Description("Veterinarian ID when multiple veterinarians share the same name.")]
            string? veterinarianId = null)
        {
            // Obtain the owner's identity from the authenticated MCP request.
            var ownerId = _userManager.GetUserId(user);

            if (ownerId is null || !user.IsInRole("Owner"))
            {
                throw new McpException(
                    "An authenticated owner account is required.");
            }

            if (string.IsNullOrWhiteSpace(petName) ||
                string.IsNullOrWhiteSpace(serviceName))
            {
                throw new McpException(
                    "Pet name and clinic service name are required.");
            }

            var clinicNow = TimeZoneInfo.ConvertTime(
                DateTimeOffset.UtcNow,
                AppointmentService.ClinicTimeZone);

            var today = DateOnly.FromDateTime(clinicNow.DateTime);

            if (date < today)
            {
                throw new McpException(
                    "The requested date cannot be in the past.");
            }

            // Search exclusively among the authenticated owner's active pets.
            var pets = await _appointmentService
                .ListPetOptionsAsync(ownerId);

            var matchingPets = pets
                .Where(p => string.Equals(
                    p.Name,
                    petName.Trim(),
                    StringComparison.OrdinalIgnoreCase))
                .Where(p => !petId.HasValue || p.Id == petId.Value)
                .ToList();

            if (matchingPets.Count == 0)
            {
                throw new McpException(
                    "No matching pet was found in your account.");
            }

            if (matchingPets.Count > 1)
            {
                var ids = string.Join(", ", matchingPets.Select(p => p.Id));

                throw new McpException(
                    $"Multiple pets have this name. Specify a pet ID: {ids}.");
            }

            var pet = matchingPets.Single();

            // Resolve the requested service using the active service catalog.
            var services = await _appointmentService
                .ListClinicServiceOptionsAsync();

            var matchingServices = services
                .Where(s => string.Equals(
                    s.Name,
                    serviceName.Trim(),
                    StringComparison.OrdinalIgnoreCase))
                .ToList();

            if (matchingServices.Count == 0)
            {
                var availableServices = string.Join(
                    ", ", services.Select(s => s.Name));

                throw new McpException(
                    $"Service not found. Available services: {availableServices}.");
            }

            if (matchingServices.Count > 1)
            {
                throw new McpException(
                    "Multiple clinic services match this name.");
            }

            var service = matchingServices.Single();

            string? selectedVeterinarianId = null;

            // Without a preferred veterinarian, consider all eligible veterinarians.
            if (!string.IsNullOrWhiteSpace(veterinarianName) ||
                !string.IsNullOrWhiteSpace(veterinarianId))
            {
                var veterinarians = await _appointmentService
                    .ListVeterinarianOptionsAsync(service.Id);

                var matchingVeterinarians = veterinarians
                    .Where(v => string.IsNullOrWhiteSpace(veterinarianName) ||
                        string.Equals(
                            v.Name,
                            veterinarianName.Trim(),
                            StringComparison.OrdinalIgnoreCase))
                    .Where(v => string.IsNullOrWhiteSpace(veterinarianId) ||
                        v.Id == veterinarianId.Trim())
                    .ToList();

                if (matchingVeterinarians.Count == 0)
                {
                    throw new McpException(
                        "The requested veterinarian is unavailable for this service.");
                }

                if (matchingVeterinarians.Count > 1)
                {
                    var ids = string.Join(
                        ", ", matchingVeterinarians.Select(v => v.Id));

                    throw new McpException(
                        $"Multiple veterinarians have this name. Specify a veterinarian ID: {ids}.");
                }

                selectedVeterinarianId = matchingVeterinarians.Single().Id;
            }

            // Delegate all scheduling rules to the existing appointment service.
            var result = await _appointmentService.ListAvailableSlotsAsync(
                ownerId,
                pet.Id,
                service.Id,
                date,
                selectedVeterinarianId);

            if (result is null)
            {
                throw new McpException(
                    "The selected pet or clinic service is no longer available.");
            }

            return result;
        }

        [McpServerTool(
            Name = "create_appointment",
            ReadOnly = false,
            UseStructuredContent = true)]
        [Description(
            "Creates an appointment request for the authenticated owner's pet. " +
            "Use get_available_slots first to obtain the correct identifiers " +
            "and available times. Only call this tool after the owner explicitly " +
            "confirms the pet, service, veterinarian, date and time. " +
            "New appointments are pending until approved by the clinic.")]
        public async Task<AppointmentCreatedDto> CreateAppointmentAsync(
            ClaimsPrincipal user,
            [Description("Pet ID returned by get_available_slots.")]
            int petId,

            [Description("Clinic service ID returned by get_available_slots.")]
            int clinicServiceId,

            [Description("Veterinarian ID returned by get_available_slots.")]
            string veterinarianId,

            [Description("Appointment date in YYYY-MM-DD format.")]
            DateOnly date,

            [Description("Appointment start time in HH:mm format, using clinic local time.")]
            string startTime,

            [Description("Optional note from the pet owner. Maximum 700 characters.")]
            string? ownerNote = null)
        {
            // The owner identity must always come from the authenticated request.
            var ownerId = _userManager.GetUserId(user);

            if (ownerId is null || !user.IsInRole("Owner"))
            {
                throw new McpException(
                    "An authenticated owner account is required.");
            }

            if (petId <= 0 ||
                clinicServiceId <= 0 ||
                string.IsNullOrWhiteSpace(veterinarianId))
            {
                throw new McpException(
                    "A valid pet, clinic service and veterinarian are required.");
            }

            // Enforce the same time format returned by get_available_slots.
            if (!TimeOnly.TryParseExact(
                    startTime,
                    "HH:mm",
                    System.Globalization.CultureInfo.InvariantCulture,
                    System.Globalization.DateTimeStyles.None,
                    out var time))
            {
                throw new McpException(
                    "Invalid start time. Use the HH:mm format.");
            }

            if (date == DateOnly.MaxValue || date == DateOnly.MinValue)
            {
                throw new McpException("Invalid appointment date.");
            }

            // Convert the clinic's local date and time to UTC before booking.
            var localDateTime = date.ToDateTime(time);

            var scheduledFor = new DateTimeOffset(
                TimeZoneInfo.ConvertTimeToUtc(
                    localDateTime,
                    AppointmentService.ClinicTimeZone));

            var input = new CreateAppointmentDto(
                PetId: petId,
                ClinicServiceId: clinicServiceId,
                VeterinarianId: veterinarianId.Trim(),
                ScheduledFor: scheduledFor,
                OwnerNote: ownerNote);

            // Revalidate ownership, availability and scheduling conflicts.
            // A previously available slot may have been booked by another owner.
            var (appointmentId, error) =
                await _appointmentService.CreateAsync(ownerId, input);

            if (error is not null || appointmentId is null)
            {
                throw new McpException(
                    error ?? "The appointment could not be created.");
            }
            
            return new AppointmentCreatedDto(
                AppointmentId: appointmentId.Value,
                Date: date,
                StartTime: startTime,
                Status: "Pending",
                Message: "Appointment requested successfully. Awaiting clinic approval.");
        }
    }
}