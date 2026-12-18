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
    public class VaccinesController : Controller
    {
        private readonly AppDbContext _dbContext;

        public VaccinesController(AppDbContext dbContext)
        {
            _dbContext = dbContext;
        }

        [HttpGet]
        public async Task<IActionResult> Index()
        {
            // Include inactive vaccines so administrators can reactivate them.
            var vaccines = await _dbContext.Vaccines
                .AsNoTracking()
                .OrderBy(v => v.Name)
                .Select(v => new VaccineListItemViewModel
                {
                    Id = v.Id,
                    Name = v.Name,
                    IsActive = v.IsActive
                })
                .ToListAsync();

            return View(vaccines);
        }

        [HttpGet]
        public IActionResult Create()
        {
            return View(new VaccineCreateViewModel());
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(VaccineCreateViewModel model)
        {
            if (!ModelState.IsValid)
            {
                return View(model);
            }

            var vaccine = new Vaccine
            {
                Name = model.Name.Trim()
            };

            _dbContext.Vaccines.Add(vaccine);

            try
            {
                await _dbContext.SaveChangesAsync();
            }
            catch (DbUpdateException ex) when (IsDuplicateVaccineName(ex))
            {
                ModelState.AddModelError(
                    nameof(model.Name),
                    "A vaccine with this name already exists.");

                return View(model);
            }

            return RedirectToAction(nameof(Index));
        }

        [HttpGet]
        public async Task<IActionResult> Edit([FromRoute] int id)
        {
            var model = await _dbContext.Vaccines
                .Where(v => v.Id == id)
                .Select(v => new VaccineEditViewModel
                {
                    Name = v.Name,
                    IsActive = v.IsActive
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
        public async Task<IActionResult> Edit([FromRoute] int id, VaccineEditViewModel model)
        {
            var vaccine = await _dbContext.Vaccines.FindAsync(id);

            if (vaccine is null)
            {
                return NotFound();
            }

            if (!ModelState.IsValid)
            {
                return View(model);
            }

            var newName = model.Name.Trim();
            var nameChanged = vaccine.Name != newName;

            await using var transaction = await _dbContext.Database.BeginTransactionAsync();

            if (nameChanged)
            {
                // Prevent a dose from being inserted between the history check and the rename.
                await _dbContext.Database.ExecuteSqlRawAsync(
                    """LOCK TABLE "VaccinationRecords" IN SHARE MODE""");

                var hasVaccinationRecords = await _dbContext.VaccinationRecords
                    .AnyAsync(record => record.VaccineId == id);

                if (hasVaccinationRecords)
                {
                    ModelState.AddModelError(
                        nameof(model.Name),
                        "This vaccine has vaccination records and cannot be renamed.");

                    return View(model);
                }

                vaccine.Name = newName;
            }

            vaccine.IsActive = model.IsActive;

            try
            {
                await _dbContext.SaveChangesAsync();
                await transaction.CommitAsync();
            }
            catch (DbUpdateException ex) when (IsDuplicateVaccineName(ex))
            {
                ModelState.AddModelError(
                    nameof(model.Name),
                    "A vaccine with this name already exists.");

                return View(model);
            }

            return RedirectToAction(nameof(Index));
        }

        private static bool IsDuplicateVaccineName(DbUpdateException exception)
        {
            // Only this constraint identifies a duplicate vaccine name.
            return exception.InnerException is PostgresException pg &&
                   pg.SqlState == PostgresErrorCodes.UniqueViolation &&
                   pg.ConstraintName == "IX_Vaccines_Name";
        }
    }
}