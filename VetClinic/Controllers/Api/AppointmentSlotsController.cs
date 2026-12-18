using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using VetClinic.Dtos;
using VetClinic.Models;
using VetClinic.Services;

namespace VetClinic.Controllers.Api
{
    [ApiController]
    [Route("api/appointments")]
    [Authorize(Roles = "Owner")]
    public class AppointmentSlotsController : ControllerBase
    {
        private readonly AppointmentService _appointmentService;
        private readonly UserManager<User> _userManager;

        public AppointmentSlotsController(
            AppointmentService appointmentService,
            UserManager<User> userManager)
        {
            _appointmentService = appointmentService;
            _userManager = userManager;
        }

        // GET: api/appointments/available-slots
        [HttpGet("available-slots")]
        public async Task<ActionResult<AvailableSlotsDto>> GetAvailableSlots(
            [FromQuery] int petId,
            [FromQuery] int clinicServiceId,
            [FromQuery] DateOnly date,
            [FromQuery] string? veterinarianId = null)
        {
            // Always obtain the owner's identity from the authenticated request.
            var ownerId = _userManager.GetUserId(User);

            if (ownerId is null)
            {
                return Unauthorized();
            }

            if (petId <= 0 || clinicServiceId <= 0)
            {
                return BadRequest(
                    "A valid pet and clinic service are required.");
            }

            // Validate the requested date using the clinic's local time zone.
            var clinicNow = TimeZoneInfo.ConvertTime(
                DateTimeOffset.UtcNow,
                AppointmentService.ClinicTimeZone);

            var today = DateOnly.FromDateTime(clinicNow.DateTime);

            if (date < today || date == DateOnly.MaxValue)
            {
                return BadRequest(
                    "Select a valid appointment date that is not in the past.");
            }

            // Reuse the same availability calculation used by the MCP tools.
            var result = await _appointmentService.ListAvailableSlotsAsync(
                ownerId,
                petId,
                clinicServiceId,
                date,
                string.IsNullOrWhiteSpace(veterinarianId)
                    ? null
                    : veterinarianId.Trim());

            if (result is null)
            {
                return NotFound(
                    "The selected pet or clinic service is unavailable.");
            }

            // A valid search with no available times still returns HTTP 200.
            return Ok(result);
        }
    }
}