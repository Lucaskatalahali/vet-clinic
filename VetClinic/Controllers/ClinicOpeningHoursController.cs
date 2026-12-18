using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using VetClinic.Data;
using VetClinic.Models;
using VetClinic.ViewModels;
using VetClinic.Services;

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

            // Weekdays are stored as text. Sort the schedule from Monday to Sunday.
            var model = openingHours
                .OrderBy(h => h.DayOfWeek == DayOfWeek.Sunday
                    ? 7
                    : (int)h.DayOfWeek)
                .ThenBy(h => h.StartTime)
                .Select(ToListItemViewModel)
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
            if (!ModelState.IsValid)
            {
                return View(model);
            }

            await using var transaction = await _dbContext.Database.BeginTransactionAsync();

            // Coordinate clinic schedule edits with availability submissions.
            await _dbContext.Database.ExecuteSqlRawAsync(
                """LOCK TABLE "ClinicOpeningHours" IN SHARE ROW EXCLUSIVE MODE""");

            var openingHours = await _dbContext.ClinicOpeningHours.FindAsync(id);

            if (openingHours is null)
            {
                return NotFound();
            }

            // Moving an interval to another weekday can remove coverage from its original day.
            var originalDay = openingHours.DayOfWeek;

            openingHours.DayOfWeek = model.DayOfWeek!.Value;
            openingHours.StartTime = model.StartTime!.Value;
            openingHours.EndTime = model.EndTime!.Value;

            if (!await TrySaveOpeningHoursAsync())
            {
                return View(model);
            }

            var conflict = await FindAvailabilityConflictAsync(originalDay);

            if (conflict is not null)
            {
                await transaction.RollbackAsync();
                ModelState.AddModelError(string.Empty, conflict);
                return View(model);
            }

            await transaction.CommitAsync();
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

            // Display the selected interval without exposing the entity to the view.
            return View(ToListItemViewModel(openingHours));
        }

        [HttpPost]
        [ActionName(nameof(Delete))]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed([FromRoute] int id)
        {
            await using var transaction =
                await _dbContext.Database.BeginTransactionAsync();

            // Prevent concurrent modifications to the clinic's opening hours.
            await _dbContext.Database.ExecuteSqlRawAsync(
                """LOCK TABLE "ClinicOpeningHours" IN SHARE ROW EXCLUSIVE MODE""");

            var openingHours = await _dbContext.ClinicOpeningHours.FindAsync(id);

            if (openingHours is null)
            {
                return NotFound();
            }

            _dbContext.ClinicOpeningHours.Remove(openingHours);
            await _dbContext.SaveChangesAsync();

            // Check the remaining intervals before making the deletion permanent.
            var conflict = await FindAvailabilityConflictAsync(
                openingHours.DayOfWeek);

            if (conflict is not null)
            {
                await transaction.RollbackAsync();

                ModelState.AddModelError(string.Empty, conflict);

                // Restore the confirmation view with the expected ViewModel.
                return View(nameof(Delete), ToListItemViewModel(openingHours));
            }

            await transaction.CommitAsync();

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

            private async Task<string?> FindAvailabilityConflictAsync(DayOfWeek day)
        {
            var openingHours = await _dbContext.ClinicOpeningHours
                .AsNoTracking()
                .Where(h => h.DayOfWeek == day)
                .OrderBy(h => h.StartTime)
                .ToListAsync();

            var availabilities = await _dbContext.VeterinarianAvailabilities
                .Where(a => a.DayOfWeek == day)
                .OrderBy(a => a.StartTime)
                .ThenBy(a => a.Id)
                .Select(a => new
                {
                    a.StartTime,
                    a.EndTime
                })
                .ToListAsync();

            foreach (var availability in availabilities)
            {
                if (!ClinicScheduleRules.CoversInterval(
                        openingHours, availability.StartTime, availability.EndTime))
                {
                    return $"A veterinarian is scheduled on {day} from " +
                           $"{availability.StartTime:HH:mm} to {availability.EndTime:HH:mm}. " +
                           "Adjust that availability before changing the clinic's opening hours.";
                }
            }

            return null;
        }

        private static ClinicOpeningHoursListItemViewModel ToListItemViewModel(ClinicOpeningHours openingHours)
        {
            // Expose only the information required by the list and deletion views.
            return new ClinicOpeningHoursListItemViewModel
            {
                Id = openingHours.Id,
                DayOfWeek = openingHours.DayOfWeek,
                StartTime = openingHours.StartTime,
                EndTime = openingHours.EndTime
            };
        }
    }
}