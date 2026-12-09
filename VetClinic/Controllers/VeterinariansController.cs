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
    public class VeterinariansController : Controller
    {
        private readonly VeterinarianService _veterinarianService;
        private readonly UserManager<User> _userManager;

        public VeterinariansController(VeterinarianService veterinarianService, UserManager<User> userManager)
        {
            _veterinarianService = veterinarianService;
            _userManager = userManager;
        }

        [HttpGet]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> Create()
        {
            var model = new VeterinarianCreateViewModel();
            await PopulateOptionsAsync(model);

            return View(model);
        }

        [HttpPost]
        [Authorize(Roles = "Admin")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(VeterinarianCreateViewModel model)
        {
            if (!ModelState.IsValid)
            {
                await PopulateOptionsAsync(model);
                return View(model);
            }

            var dto = new CreateVeterinarianDto(
                model.Name,
                model.Email,
                model.Password,
                model.PhoneNumber,
                model.LicenseNumber,
                model.SelectedSpecialtyIds ?? [],
                model.SelectedClinicServiceIds);

            var (result, userId) = await _veterinarianService.CreateAsync(dto);

            if (!result.Succeeded)
            {
                foreach (var error in result.Errors)
                {
                    ModelState.AddModelError(string.Empty, error.Description);
                }

                await PopulateOptionsAsync(model);
                return View(model);
            }

            TempData["SuccessMessage"] = "Veterinarian account created successfully.";
            return RedirectToAction(nameof(Details), new { id = userId });
        }

        [HttpGet]
        [Authorize(Roles = "Veterinarian, Admin")]
        public async Task<IActionResult> Details([FromRoute] string id)
        {
            var currentUserId = _userManager.GetUserId(User);
            var isAdmin = User.IsInRole("Admin");

            if(!isAdmin && currentUserId != id)
            {
                return Forbid();
            }

            var veterinarianDto = await _veterinarianService.GetDetailsAsync(id);

            if(veterinarianDto is null)
            {
                return NotFound();
            }

            return View(new VeterinarianDetailsViewModel
            {
                Name = veterinarianDto.Name,
                Email = veterinarianDto.Email,
                LicenseNumber = veterinarianDto.LicenseNumber,
                PhoneNumber = veterinarianDto.PhoneNumber,
                Specialties = veterinarianDto.Specialties,
                ClinicServices = veterinarianDto.ClinicServices,
                IsActive = veterinarianDto.IsActive
            });
        }

        [HttpGet]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> List()
        {
            var veterinarians = await _veterinarianService.ListAsync();

            var model = veterinarians.Select(v => new VeterinarianListItemViewModel
            {
                Id = v.Id,
                Name = v.Name,
                LicenseNumber = v.LicenseNumber,
                IsActive = v.IsActive
            })
                .ToList();

            return View(model);
        }

        [HttpGet]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> Edit([FromRoute] string id)
        {
            var veterinarian = await _veterinarianService.GetForEditAsync(id);

            if (veterinarian is null)
            {
                return NotFound();
            }

            var model = new VeterinarianEditViewModel
            {
                Name = veterinarian.Name,
                PhoneNumber = veterinarian.PhoneNumber,
                LicenseNumber = veterinarian.LicenseNumber,
                SelectedSpecialtyIds = veterinarian.SpecialtyIds.ToList(),
                SelectedClinicServiceIds = veterinarian.ClinicServiceIds.ToList(),
                SpecialtyOptions = await GetSpecialtyOptionsAsync(),
                ClinicServiceOptions = await GetClinicServiceOptionsAsync()
            };

            return View(model);
        }

        [HttpPost]
        [Authorize(Roles = "Admin")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit([FromRoute] string id, VeterinarianEditViewModel model)
        {
            if (ModelState.IsValid)
            {
                var dto = new UpdateVeterinarianDto(
                    Name: model.Name,
                    PhoneNumber: model.PhoneNumber,
                    LicenseNumber: model.LicenseNumber,
                    SpecialtyIds: model.SelectedSpecialtyIds ?? [],
                    ClinicServiceIds: model.SelectedClinicServiceIds);

                var result = await _veterinarianService.UpdateAsync(id, dto);

                if (result is null)
                {
                    return NotFound();
                }

                if (result.Succeeded)
                {
                    TempData["SuccessMessage"] = "Veterinarian profile updated successfully.";
                    return RedirectToAction(nameof(Details), new { id });
                }

                foreach (var error in result.Errors)
                {
                    ModelState.AddModelError(string.Empty, error.Description);
                }
            }

            model.SpecialtyOptions = await GetSpecialtyOptionsAsync();
            model.ClinicServiceOptions = await GetClinicServiceOptionsAsync();

            return View(model);
        }

        [HttpGet]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> Deactivate([FromRoute] string id)
        {
            var veterinarian = await _veterinarianService.GetDetailsAsync(id);

            if (veterinarian is null)
            {
                return NotFound();
            }

            var model = new VeterinarianListItemViewModel
            {
                Id = id,
                Name = veterinarian.Name,
                LicenseNumber = veterinarian.LicenseNumber,
                IsActive = veterinarian.IsActive
            };

            return View(model);
        }

        [HttpPost]
        [ActionName(nameof(Deactivate))]
        [Authorize(Roles = "Admin")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeactivateConfirmed([FromRoute] string id)
        {
            var result = await _veterinarianService.DeactivateAsync(id);

            if (result is null)
            {
                return NotFound();
            }

            if (!result.Succeeded)
            {
                foreach (var error in result.Errors)
                {
                    ModelState.AddModelError(string.Empty, error.Description);
                }

                return await Deactivate(id);
            }

            TempData["SuccessMessage"] = "Veterinarian profile deactivated successfully.";
            return RedirectToAction(nameof(Details), new { id });
        }

        [HttpPost]
        [Authorize(Roles = "Admin")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Reactivate([FromRoute] string id)
        {
            var succeeded = await _veterinarianService.ReactivateAsync(id);

            if (!succeeded)
            {
                return NotFound();
            }

            TempData["SuccessMessage"] = "Veterinarian profile reactivated successfully.";
            return RedirectToAction(nameof(Details), new { id });
        }

        private async Task<List<SelectListItem>> GetSpecialtyOptionsAsync()
        {
            var specialties = await _veterinarianService.ListSpecialtyOptionsAsync();

            return specialties
                .Select(s => new SelectListItem
                {
                    Value = s.Id.ToString(),
                    Text = s.Name
                })
                .ToList();
        }

        private async Task<List<SelectListItem>> GetClinicServiceOptionsAsync()
        {
            var clinicServices = await _veterinarianService.ListClinicServiceOptionsAsync();

            return clinicServices
                .Select(s => new SelectListItem
                {
                    Value = s.Id.ToString(),
                    Text = s.IsActive ? s.Name : $"{s.Name} (inactive)"
                })
                .ToList();
        }

        private async Task PopulateOptionsAsync(VeterinarianCreateViewModel model)
        {
            model.SpecialtyOptions = await GetSpecialtyOptionsAsync();
            model.ClinicServiceOptions = await GetClinicServiceOptionsAsync();
        }
    }
}