using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using VetClinic.Dtos;
using VetClinic.Models;
using VetClinic.Services;
using VetClinic.ViewModels;

namespace VetClinic.Controllers
{
    public class VaccinationRecordsController : Controller
    {
        private readonly VaccinationService _vaccinationService;
        private readonly UserManager<User> _userManager;

        public VaccinationRecordsController(
            VaccinationService vaccinationService,
            UserManager<User> userManager)
        {
            _vaccinationService = vaccinationService;
            _userManager = userManager;
        }

        // GET: VaccinationRecords/Index/5
        [HttpGet]
        [Authorize(Roles = "Owner")]
        public async Task<IActionResult> Index([FromRoute] int id)
        {
            var ownerId = _userManager.GetUserId(User);

            if (ownerId is null)
            {
                return Challenge();
            }

            var history = await _vaccinationService
                .GetHistoryForOwnerAsync(id, ownerId);

            // Return the same response for missing and inaccessible pets.
            if (history is null)
            {
                return NotFound();
            }

            // Reuse the loaded history to avoid querying the database twice.
            var model = new VaccinationRecordsViewModel
            {
                History = history,
                Schedule = VaccinationService.BuildSchedule(history)
            };

            return View(model);
        }

        // GET: VaccinationRecords/Edit/5
        [HttpGet]
        [Authorize(Roles = "Veterinarian")]
        public async Task<IActionResult> Edit([FromRoute] int id)
        {
            var veterinarianId = _userManager.GetUserId(User);

            if (veterinarianId is null)
            {
                return Challenge();
            }

            var record = await _vaccinationService.GetForEditAsync(
                id, veterinarianId);

            if (record is null)
            {
                return NotFound();
            }

            var model = new VaccinationRecordEditViewModel
            {
                VaccineId = record.VaccineId,
                NextDoseDate = record.NextDoseDate
            };

            await PopulateEditFormAsync(model, record);

            return View(model);
        }

        // POST: VaccinationRecords/Edit/5
        [HttpPost]
        [Authorize(Roles = "Veterinarian")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(
            [FromRoute] int id,
            VaccinationRecordEditViewModel model)
        {
            var veterinarianId = _userManager.GetUserId(User);

            if (veterinarianId is null)
            {
                return Challenge();
            }

            // Retrieve trusted appointment data and verify access to the record.
            var record = await _vaccinationService.GetForEditAsync(
                id, veterinarianId);

            if (record is null)
            {
                return NotFound();
            }

            if (ModelState.IsValid)
            {
                var dto = new UpdateVaccinationRecordDto(
                    model.VaccineId!.Value,
                    model.NextDoseDate);

                var (found, error) = await _vaccinationService.UpdateAsync(
                    id, veterinarianId, dto);

                if (!found)
                {
                    return NotFound();
                }

                if (error is null)
                {
                    TempData["SuccessMessage"] =
                        "Vaccination record updated successfully.";

                    return RedirectToAction(
                        "Details",
                        "Appointments",
                        new { id = record.AppointmentId });
                }

                ModelState.AddModelError(string.Empty, error);
            }

            // Preserve submitted values and restore the read-only information.
            await PopulateEditFormAsync(model, record);

            return View(model);
        }

        private async Task PopulateEditFormAsync(
            VaccinationRecordEditViewModel model,
            VaccinationRecordEditDto record)
        {
            model.PetName = record.PetName;
            model.AdministeredOn = record.AdministeredOn;

            // Keep the original vaccine selectable even if it was discontinued.
            var vaccines = await _vaccinationService
                .ListVaccineOptionsAsync(record.VaccineId);

            model.VaccineOptions = vaccines
                .Select(v => new SelectListItem
                {
                    Value = v.Id.ToString(),
                    Text = v.Name
                })
                .ToList();
        }

        // GET: VaccinationRecords/Delete/5
        [HttpGet]
        [Authorize(Roles = "Veterinarian")]
        public async Task<IActionResult> Delete([FromRoute] int id)
        {
            var veterinarianId = _userManager.GetUserId(User);

            if (veterinarianId is null)
            {
                return Challenge();
            }

            var record = await _vaccinationService.GetForEditAsync(
                id, veterinarianId);

            if (record is null)
            {
                return NotFound();
            }

            return View(record);
        }

        // POST: VaccinationRecords/Delete/5
        [HttpPost]
        [ActionName("Delete")]
        [Authorize(Roles = "Veterinarian")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed([FromRoute] int id)
        {
            var veterinarianId = _userManager.GetUserId(User);

            if (veterinarianId is null)
            {
                return Challenge();
            }

            // Retrieve the original appointment ID for the return navigation.
            var record = await _vaccinationService.GetForEditAsync(
                id, veterinarianId);

            if (record is null)
            {
                return NotFound();
            }

            var deleted = await _vaccinationService.DeleteAsync(
                id, veterinarianId);

            if (!deleted)
            {
                return NotFound();
            }

            TempData["SuccessMessage"] =
                "Vaccination record deleted successfully.";

            return RedirectToAction(
                "Details",
                "Appointments",
                new { id = record.AppointmentId });
        }
    }
}