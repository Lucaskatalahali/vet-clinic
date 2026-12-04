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

        // GET: Pets
        [Authorize(Roles = "Owner")]
        public async Task<IActionResult> Index()
        {
            var ownerId = _userManager.GetUserId(User);

            if(ownerId is null)
            {
                return Challenge();
            }

            var pets = await _dbContext.Pets
                .Where(p => p.OwnerId == ownerId && p.ArchivedAt == null)
                .OrderBy(p => p.Name)
                .ThenBy(p => p.Id)
                .Select(p => new PetListItemViewModel
                {
                    Id = p.Id,
                    Name = p.Name,
                    SpeciesName = p.Species.Name,
                    Breed = p.Breed
                })
                .ToListAsync();

            return View(pets);
        }

        // GET: Pets/Details/5
        [HttpGet]
        [Authorize(Roles = "Owner")]
        public async Task<IActionResult> Details([FromRoute] int id)
        {
            var ownerId = _userManager.GetUserId(User);

            if(ownerId is null)
            {
                return Challenge();
            }

            // Only show active pets belonging to the signed-in owner.
            var pet = await _dbContext.Pets
                .Where(p => p.Id == id && p.OwnerId == ownerId && p.ArchivedAt == null)
                .Select(p => new PetDetailsViewModel
                {
                    Id = p.Id,
                    Name = p.Name,
                    SpeciesName = p.Species.Name,
                    Breed = p.Breed,
                    BirthDate = p.BirthDate,
                    WeightKg = p.WeightKg
                }).SingleOrDefaultAsync();

            if(pet is null)
            {
                return NotFound();  
            }
            return View(pet);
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
