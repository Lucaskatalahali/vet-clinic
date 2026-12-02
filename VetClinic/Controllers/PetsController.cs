using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using VetClinic.Data;
using VetClinic.Models;
using VetClinic.ViewModels;

namespace VetClinic.Controllers
{
    public class PetsController : Controller
    {
        private readonly AppDbContext _dbContext;
        private readonly UserManager<User> _userManager;

        public PetsController(AppDbContext dbContext, UserManager<User> userManager)
        {
            _dbContext = dbContext;
            _userManager = userManager;
        }

        private Task<List<SelectListItem>> GetActiveSpeciesOptionsAsync()
        {
            return _dbContext.Species
                .Where(s => s.IsActive)
                .OrderBy(s => s.Name)
                .Select(s => new SelectListItem
                {
                    Value = s.Id.ToString(),
                    Text = s.Name
                })
                .ToListAsync();
        }

        [HttpGet]
        [Authorize(Roles = "Owner")]
        public async Task<IActionResult> Create()
        {
            var model = new PetCreateViewModel
            {
                SpeciesOptions = await GetActiveSpeciesOptionsAsync()
            };

            return View(model);
        }

        [HttpPost]
        [Authorize(Roles = "Owner")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(PetCreateViewModel model)
        {
            var ownerId = _userManager.GetUserId(User);
            if (ownerId is null)
            {
                return Challenge();
            }

            if (model.SpeciesId is int speciesId)
            {
                var isActiveSpecies = await _dbContext.Species
                    .AnyAsync(s => s.Id == speciesId && s.IsActive);

                if (!isActiveSpecies)
                {
                    ModelState.AddModelError(
                        nameof(model.SpeciesId),
                        "This species is no longer available. Please select another one.");
                }
            }

            if (!ModelState.IsValid)
            {
                model.SpeciesOptions = await GetActiveSpeciesOptionsAsync();
                return View(model);
            }

            var pet = new Pet
            {
                Name = model.Name.Trim(),
                SpeciesId = model.SpeciesId!.Value,
                Breed = model.Breed?.Trim(),
                BirthDate = model.BirthDate!.Value,
                WeightKg = model.WeightKg!.Value,
                OwnerId = ownerId
            };

            _dbContext.Pets.Add(pet);
            await _dbContext.SaveChangesAsync();

            return RedirectToAction("Index", "Home");
        }
    }
}
