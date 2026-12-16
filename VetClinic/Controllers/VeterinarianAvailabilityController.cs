using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using VetClinic.Dtos;
using VetClinic.Models;
using VetClinic.Services;
using VetClinic.ViewModels;

namespace VetClinic.Controllers
{
    [Authorize(Roles = "Admin,Veterinarian")]
    [Route("Veterinarians/{veterinarianId}/Availability")]
    public class VeterinarianAvailabilityController : Controller
    {
        private readonly VeterinarianService _veterinarianService;
        private readonly UserManager<User> _userManager;

        public VeterinarianAvailabilityController(
            VeterinarianService veterinarianService,
            UserManager<User> userManager)
        {
            _veterinarianService = veterinarianService;
            _userManager = userManager;
        }

        [HttpGet("")]
        public async Task<IActionResult> Index(
            [FromRoute] string veterinarianId)
        {
            // Administrators can view all schedules.
            // Veterinarians can only view their own availability.
            if (!User.IsInRole("Admin"))
            {
                var currentUserId = _userManager.GetUserId(User);

                if (currentUserId is null)
                {
                    return Challenge();
                }

                // Prevent access to another veterinarian's schedule
                // by manually changing the URL.
                if (currentUserId != veterinarianId)
                {
                    return Forbid();
                }
            }

            var intervals = await _veterinarianService
                .ListAvailabilityAsync(veterinarianId);

            if (intervals is null)
            {
                return NotFound();
            }

            return View(intervals);
        }

        [HttpGet("Create")]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> Create(
            [FromRoute] string veterinarianId)
        {
            // Verify the parent profile before opening the availability form.
            if (await _veterinarianService.GetDetailsAsync(veterinarianId) is null)
            {
                return NotFound();
            }

            return View(new VeterinarianAvailabilityFormViewModel());
        }

        [HttpPost("Create")]
        [Authorize(Roles = "Admin")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(
            [FromRoute] string veterinarianId,
            VeterinarianAvailabilityFormViewModel model)
        {
            if (!ModelState.IsValid)
            {
                return View(model);
            }

            var result = await _veterinarianService.AddAvailabilityAsync(
                veterinarianId, ToDto(model));

            return SaveResponse(veterinarianId, model, result);
        }

        [HttpGet("Edit/{id:int}")]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> Edit(
            [FromRoute] string veterinarianId,
            [FromRoute] int id)
        {
            var interval = await _veterinarianService
                .GetAvailabilityAsync(veterinarianId, id);

            if (interval is null)
            {
                return NotFound();
            }

            var model = new VeterinarianAvailabilityFormViewModel
            {
                DayOfWeek = interval.DayOfWeek,
                StartTime = interval.StartTime,
                EndTime = interval.EndTime
            };

            return View(model);
        }

        [HttpPost("Edit/{id:int}")]
        [Authorize(Roles = "Admin")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(
            [FromRoute] string veterinarianId,
            [FromRoute] int id,
            VeterinarianAvailabilityFormViewModel model)
        {
            if (!ModelState.IsValid)
            {
                return View(model);
            }

            var result = await _veterinarianService.UpdateAvailabilityAsync(
                veterinarianId, id, ToDto(model));

            return SaveResponse(veterinarianId, model, result);
        }

        [HttpGet("Delete/{id:int}")]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> Delete(
            [FromRoute] string veterinarianId,
            [FromRoute] int id)
        {
            var interval = await _veterinarianService
                .GetAvailabilityAsync(veterinarianId, id);

            if (interval is null)
            {
                return NotFound();
            }

            return View(interval);
        }

        [HttpPost("Delete/{id:int}")]
        [ActionName(nameof(Delete))]
        [Authorize(Roles = "Admin")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(
            [FromRoute] string veterinarianId,
            [FromRoute] int id)
        {
            var removed = await _veterinarianService
                .RemoveAvailabilityAsync(veterinarianId, id);

            if (!removed)
            {
                return NotFound();
            }

            return RedirectToAction(nameof(Index), new { veterinarianId });
        }

        private static SaveVeterinarianAvailabilityDto ToDto(
            VeterinarianAvailabilityFormViewModel model)
        {
            // Called after MVC validates all three required fields.
            return new SaveVeterinarianAvailabilityDto(
                model.DayOfWeek!.Value,
                model.StartTime!.Value,
                model.EndTime!.Value);
        }

        private IActionResult SaveResponse(
            string veterinarianId,
            VeterinarianAvailabilityFormViewModel model,
            (bool Found, string? Error) result)
        {
            if (!result.Found)
            {
                return NotFound();
            }

            if (result.Error is not null)
            {
                ModelState.AddModelError(string.Empty, result.Error);
                return View(model);
            }

            return RedirectToAction(nameof(Index), new { veterinarianId });
        }
    }
}