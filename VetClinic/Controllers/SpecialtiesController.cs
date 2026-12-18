using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using VetClinic.Data;
using VetClinic.Models;
using VetClinic.ViewModels;

namespace VetClinic.Controllers
{
    [Authorize(Roles = "Admin")]
    public class SpecialtiesController : Controller
    {
        private readonly AppDbContext _dbContext;

        public SpecialtiesController(AppDbContext dbContext)
        {
            _dbContext = dbContext;
        }

        [HttpGet]
        // GET: Specialties
        [HttpGet]
        public async Task<IActionResult> Index()
        {
            // Project only the fields required by the specialty listing.
            var model = await _dbContext.Specialties
                .OrderBy(s => s.Name)
                .Select(s => new SpecialtyListItemViewModel
                {
                    Id = s.Id,
                    Name = s.Name
                })
                .ToListAsync();

            return View(model);
        }

        [HttpGet]
        public IActionResult Create()
        {
            return View(new SpecialtyCreateViewModel());
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(SpecialtyCreateViewModel model)
        {
            if (!ModelState.IsValid)
            {
                return View(model);
            }

            var specialty = new Specialty
            {
                Name = model.Name.Trim()
            };

            _dbContext.Specialties.Add(specialty);

            try
            {
                await _dbContext.SaveChangesAsync();
            }
            catch (DbUpdateException ex) when (IsDuplicateSpecialtyName(ex))
            {
                ModelState.AddModelError(nameof(model.Name), "This specialty already exists.");
                return View(model);
            }

            return RedirectToAction(nameof(Index));
        }

        [HttpGet]
        public async Task<IActionResult> Edit([FromRoute] int id)
        {
            var model = await _dbContext.Specialties
                .Where(s => s.Id == id)
                .Select(s => new SpecialtyCreateViewModel
                {
                    Name = s.Name
                })
                .SingleOrDefaultAsync();

            if (model is null)
            {
                return NotFound();
            }

            return View(model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(
            [FromRoute] int id,
            SpecialtyCreateViewModel model)
        {
            var specialty = await _dbContext.Specialties.FindAsync(id);

            if (specialty is null)
            {
                return NotFound();
            }

            if (!ModelState.IsValid)
            {
                return View(model);
            }

            specialty.Name = model.Name.Trim();

            try
            {
                await _dbContext.SaveChangesAsync();
            }
            catch (DbUpdateException ex) when (IsDuplicateSpecialtyName(ex))
            {
                ModelState.AddModelError(nameof(model.Name), "This specialty already exists.");
                return View(model);
            }

            return RedirectToAction(nameof(Index));
        }

        [HttpGet]
        public async Task<IActionResult> Delete([FromRoute] int id)
        {
            var specialty = await GetSpecialtyForDeletionAsync(id);

            if (specialty is null)
            {
                return NotFound();
            }

            return View(specialty);
        }

        [HttpPost]
        [ActionName(nameof(Delete))]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed([FromRoute] int id)
        {
            // Check for assignments in the same statement that deletes the specialty.
            var deletedCount = await _dbContext.Specialties
                .Where(s => s.Id == id)
                .Where(s => !_dbContext.Veterinarians
                    .Any(v => v.Specialties.Any(assigned => assigned.Id == s.Id)))
                .ExecuteDeleteAsync();

            if (deletedCount == 1)
            {
                return RedirectToAction(nameof(Index));
            }

            // Distinguish a missing specialty from one still assigned to a veterinarian.
            var specialty = await GetSpecialtyForDeletionAsync(id);

            if (specialty is null)
            {
                return NotFound();
            }

            ModelState.AddModelError(
                string.Empty,
                "This specialty is assigned to a veterinarian and cannot be deleted.");

            return View(nameof(Delete), specialty);
        }

        private async Task<SpecialtyListItemViewModel?> GetSpecialtyForDeletionAsync(int id)
        {
            // Retrieve only the information required by the deletion confirmation view.
            return await _dbContext.Specialties
                .AsNoTracking()
                .Where(s => s.Id == id)
                .Select(s => new SpecialtyListItemViewModel
                {
                    Id = s.Id,
                    Name = s.Name
                })
                .SingleOrDefaultAsync();
        }

        private static bool IsDuplicateSpecialtyName(DbUpdateException exception)
        {
            return exception.InnerException is PostgresException pg
                && pg.SqlState == PostgresErrorCodes.UniqueViolation
                && pg.ConstraintName == "IX_Specialties_Name";
        }
    }
}