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
    public class ClinicOpeningHoursController : Controller
    {
        private readonly AppDbContext _dbContext;

        public ClinicOpeningHoursController(AppDbContext dbContext)
        {
            _dbContext = dbContext;
        }

        [HttpGet]
        public async Task<IActionResult> Index()
        {
            var openingHours = await _dbContext.ClinicOpeningHours
                .AsNoTracking()
                .ToListAsync();

            // Weekdays are stored as text. Sort the weekly schedule from Monday to Sunday.
            var model = openingHours
                .OrderBy(h => h.DayOfWeek == DayOfWeek.Sunday ? 7 : (int)h.DayOfWeek)
                .ThenBy(h => h.StartTime)
                .ToList();

            return View(model);
        }

        [HttpGet]
        public IActionResult Create()
        {
            return View(new ClinicOpeningHoursFormViewModel());
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(ClinicOpeningHoursFormViewModel model)
        {
            if (!ModelState.IsValid)
            {
                return View(model);
            }

            var openingHours = new ClinicOpeningHours
            {
                DayOfWeek = model.DayOfWeek!.Value,
                StartTime = model.StartTime!.Value,
                EndTime = model.EndTime!.Value
            };

            _dbContext.ClinicOpeningHours.Add(openingHours);

            if (!await TrySaveOpeningHoursAsync())
            {
                return View(model);
            }

            return RedirectToAction(nameof(Index));
        }

        [HttpGet]
        public async Task<IActionResult> Edit([FromRoute] int id)
        {
            var model = await _dbContext.ClinicOpeningHours
                .Where(h => h.Id == id)
                .Select(h => new ClinicOpeningHoursFormViewModel
                {
                    DayOfWeek = h.DayOfWeek,
                    StartTime = h.StartTime,
                    EndTime = h.EndTime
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
        public async Task<IActionResult> Edit([FromRoute] int id, ClinicOpeningHoursFormViewModel model)
        {
            var openingHours = await _dbContext.ClinicOpeningHours.FindAsync(id);

            if (openingHours is null)
            {
                return NotFound();
            }

            if (!ModelState.IsValid)
            {
                return View(model);
            }

            openingHours.DayOfWeek = model.DayOfWeek!.Value;
            openingHours.StartTime = model.StartTime!.Value;
            openingHours.EndTime = model.EndTime!.Value;

            try
            {
                if (!await TrySaveOpeningHoursAsync())
                {
                    return View(model);
                }
            }
            catch (DbUpdateConcurrencyException)
            {
                // Another admin may have deleted the interval after it was loaded.
                if (!await _dbContext.ClinicOpeningHours.AnyAsync(h => h.Id == id))
                {
                    return NotFound();
                }

                throw;
            }

            return RedirectToAction(nameof(Index));
        }

        [HttpGet]
        public async Task<IActionResult> Delete([FromRoute] int id)
        {
            var openingHours = await _dbContext.ClinicOpeningHours
                .AsNoTracking()
                .SingleOrDefaultAsync(h => h.Id == id);

            if (openingHours is null)
            {
                return NotFound();
            }

            return View(openingHours);
        }

        [HttpPost]
        [ActionName(nameof(Delete))]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed([FromRoute] int id)
        {
            // A day can have several intervals. Delete only the selected one.
            var deletedCount = await _dbContext.ClinicOpeningHours
                .Where(h => h.Id == id)
                .ExecuteDeleteAsync();

            if (deletedCount == 0)
            {
                return NotFound();
            }

            return RedirectToAction(nameof(Index));
        }

        private async Task<bool> TrySaveOpeningHoursAsync()
        {
            try
            {
                await _dbContext.SaveChangesAsync();
                return true;
            }
            catch (DbUpdateException ex) when (
                ex.InnerException is PostgresException pg &&
                pg.SqlState == PostgresErrorCodes.ExclusionViolation &&
                pg.ConstraintName == "EX_ClinicOpeningHours_NoOverlap")
            {
                // The conflict depends on the weekday and both times.
                ModelState.AddModelError(
                    string.Empty,
                    "These opening hours overlap with another interval on the same day.");

                return false;
            }
        }
    }
}