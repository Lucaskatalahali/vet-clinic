using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using VetClinic.Models;
using VetClinic.ViewModels;
using VetClinic.Services;
using VetClinic.Dtos;
namespace VetClinic.Controllers
{
    public class PetsController : Controller
    {
        private readonly UserManager<User> _userManager;
        private readonly PetService _petService;

        public PetsController(UserManager<User> userManager, PetService petService)
        {
            _userManager = userManager;
            _petService = petService;
        }

        private async Task<List<SelectListItem>> BuildSpeciesOptionsAsync()
        {
            var species = await _petService.ListActiveSpeciesAsync();

            return species.Select(s => new SelectListItem
            {
                Value = s.Id.ToString(),
                Text = s.Name
            }).ToList();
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

            var pets = await _petService.ListForOwnerAsync(ownerId);

            var model = pets.Select(p => new PetListItemViewModel
                {
                    Id = p.Id,
                    Name = p.Name,
                    SpeciesName = p.SpeciesName,
                    Breed = p.Breed
                })
                .ToList();

            return View(model);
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

            var petDto = await _petService.GetDetailsAsync(id, ownerId);

            if (petDto is null)
            {
                return NotFound();  
            }

            return View(new PetDetailsViewModel
            {
                Id = petDto.Id,
                Name = petDto.Name,
                SpeciesName = petDto.SpeciesName,
                Breed = petDto.Breed,
                BirthDate = petDto.BirthDate,
                WeightKg = petDto.WeightKg
            });
        }

        [HttpGet]
        [Authorize(Roles = "Owner")]
        public async Task<IActionResult> Create()
        {
            var model = new PetCreateViewModel
            {
                SpeciesOptions = await BuildSpeciesOptionsAsync()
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

            if (!ModelState.IsValid)
            {
                model.SpeciesOptions = await BuildSpeciesOptionsAsync();
                return View(model);
            }

            var petDto = new CreatePetDto(
                model.Name,
                model.SpeciesId!.Value,
                model.Breed,
                model.BirthDate!.Value,
                model.WeightKg!.Value);

            var petId = await _petService.CreateAsync(ownerId, petDto);

            if(petId is null)
            {
                ModelState.AddModelError(
                    nameof(model.SpeciesId),
                    "This species is no longer available. Please select another one.");

                model.SpeciesOptions = await BuildSpeciesOptionsAsync();

                return View(model);
            }
            
            return RedirectToAction(nameof(Details), new { id = petId.Value });
        }

        // GET: Pets/Edit/5
        [HttpGet]
        [Authorize(Roles = "Owner")]
        public async Task<IActionResult> Edit([FromRoute] int id)
        {
            var ownerId = _userManager.GetUserId(User);

            if(ownerId is null)
            {
                return Challenge();
            }
            
            var petDto = await _petService.GetDetailsAsync(id, ownerId);

            if (petDto is null)
            {
                return NotFound();
            }

            return View(new PetEditViewModel
            {
                Name = petDto.Name,
                SpeciesName = petDto.SpeciesName,
                Breed = petDto.Breed,
                BirthDate = petDto.BirthDate,
                WeightKg = petDto.WeightKg
            });
        }

        // POST: Pets/Edit/5
        [HttpPost]
        [Authorize(Roles = "Owner")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit([FromRoute] int id, PetEditViewModel model)
        {
            var ownerId = _userManager.GetUserId(User);

            if(ownerId is null)
            {
                return Challenge();
            }

            if (!ModelState.IsValid)
            {
                var pet = await _petService.GetDetailsAsync(id, ownerId);

                if (pet is null)
                {
                    return NotFound();
                }

                model.SpeciesName = pet.SpeciesName;
                return View(model);
            }

            var petDto = new UpdatePetDto(
                model.Name,
                model.Breed,
                model.BirthDate!.Value,
                model.WeightKg!.Value);

            var updateSucceeded = await _petService.UpdateAsync(id, ownerId, petDto);

            if (!updateSucceeded)
            {
                return NotFound();
            }

            return RedirectToAction(nameof(Details), new { id });
        }

        [HttpGet]
        [Authorize(Roles = "Owner")]
        public async Task<IActionResult> Delete([FromRoute] int id)
        {
            var ownerId = _userManager.GetUserId(User);

            if (ownerId is null)
            {
                return Challenge();
            }

            var pet = await _petService.GetRemovalPreviewAsync(id, ownerId);

            if (pet is null)
            {
                return NotFound();
            }

            return View(new PetDeleteViewModel
            {
                Id = pet.Id,
                Name = pet.Name,
                HasHistory = pet.HasHistory
            });
        }

        [HttpPost]
        [ActionName("Delete")]
        [Authorize(Roles = "Owner")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed([FromRoute] int id)
        {
            var ownerId = _userManager.GetUserId(User);

            if(ownerId is null)
            {
                return Challenge();
            }

            var deleteSucceeded = await _petService.RemoveAsync(id, ownerId);

            if (!deleteSucceeded)
            {
                return NotFound();
            }

            return RedirectToAction(nameof(Index));
        }
    }
}
