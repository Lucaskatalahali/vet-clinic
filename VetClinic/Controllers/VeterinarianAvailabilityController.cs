using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VetClinic.Dtos;
using VetClinic.Services;
using VetClinic.ViewModels;

namespace VetClinic.Controllers
{
    [Authorize(Roles = "Admin")]
    [Route("Veterinarians/{veterinarianId}/Availability")]
    public class VeterinarianAvailabilityController : Controller
    {
        private readonly VeterinarianService _veterinarianService;

        public VeterinarianAvailabilityController(VeterinarianService veterinarianService)
        {
            _veterinarianService = veterinarianService;
        }

        [HttpGet("")]
        public async Task<IActionResult> Index([FromRoute] string veterinarianId)
        {
            var intervals = await _veterinarianService.ListAvailabilityAsync(veterinarianId);

            if (intervals is null)
            {
                return NotFound();
            }

            return View(intervals);
        }

        [HttpGet("Create")]
        public async Task<IActionResult> Create([FromRoute] string veterinarianId)
        {
            // Verify the parent profile before opening a form for its schedule.
            if (await _veterinarianService.GetDetailsAsync(veterinarianId) is null)
            {
                return NotFound();
            }

            return View(new VeterinarianAvailabilityFormViewModel());
        }

        [HttpPost("Create")]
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
        public async Task<IActionResult> Edit(
            [FromRoute] string veterinarianId,
            [FromRoute] int id)
        {
            var interval = await _veterinarianService.GetAvailabilityAsync(veterinarianId, id);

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
        public async Task<IActionResult> Delete(
            [FromRoute] string veterinarianId,
            [FromRoute] int id)
        {
            var interval = await _veterinarianService.GetAvailabilityAsync(veterinarianId, id);

            if (interval is null)
            {
                return NotFound();
            }

            return View(interval);
        }

        [HttpPost("Delete/{id:int}")]
        [ActionName(nameof(Delete))]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(
            [FromRoute] string veterinarianId,
            [FromRoute] int id)
        {
            var removed = await _veterinarianService.RemoveAvailabilityAsync(veterinarianId, id);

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