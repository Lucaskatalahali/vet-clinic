using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using VetClinic.Dtos;
using VetClinic.Services;
using VetClinic.ViewModels;

namespace VetClinic.Controllers
{
    public class VeterinariansController : Controller
    {
        private readonly VeterinarianService _veterinarianService;

        public VeterinariansController(VeterinarianService veterinarianService)
        {
            _veterinarianService = veterinarianService;
        }

        [HttpGet]
        public IActionResult Index()
        {
            return View();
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
                Name: model.Name,
                Email: model.Email,
                Password: model.Password,
                PhoneNumber: model.PhoneNumber,
                LicenseNumber: model.LicenseNumber,
                SpecialtyIds: model.SelectedSpecialtyIds ?? [],
                ClinicServiceIds: model.SelectedClinicServiceIds);

            var (result, _) = await _veterinarianService.CreateAsync(dto);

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
            return RedirectToAction(nameof(Create));
        }

        private async Task PopulateOptionsAsync(VeterinarianCreateViewModel model)
        {
            var specialties = await _veterinarianService.ListSpecialtyOptionsAsync();
            var clinicServices = await _veterinarianService.ListClinicServiceOptionsAsync();

            model.SpecialtyOptions = specialties
                .Select(s => new SelectListItem
                {
                    Value = s.Id.ToString(),
                    Text = s.Name
                })
                .ToList();

            model.ClinicServiceOptions = clinicServices
                .Select(s => new SelectListItem
                {
                    Value = s.Id.ToString(),
                    Text = s.IsActive ? s.Name : $"{s.Name} (inactive)"
                })
                .ToList();
        }
    }
}