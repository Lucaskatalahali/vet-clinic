using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VetClinic.Data;
using VetClinic.ViewModels;
using VetClinic.Models;
using Npgsql;
using Microsoft.AspNetCore.Authorization;

namespace VetClinic.Controllers
{
    [Authorize(Roles = "Admin")]
    public class ClinicServicesController : Controller
    {
        private readonly AppDbContext _dbContext;

        public ClinicServicesController(AppDbContext dbContext)
        {
            _dbContext = dbContext;
        }

        public async Task<IActionResult> Index()
        {
            var model = await _dbContext.ClinicServices
                .OrderBy(c => c.Name)
                .Select(c => new ClinicServiceListItemViewModel
                {
                    Id = c.Id,
                    Name = c.Name,
                    DurationMinutes = c.DurationMinutes,
                    Price = c.Price,
                    IsActive = c.IsActive
                    
                })
                .ToListAsync();

            return View(model);
        }

        // GET: Clinic Services/Create
        [HttpGet]
        public IActionResult Create()
        {
            return View();
        }

        // POST: Clinic Services/Create
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(ClinicServiceFormViewModel model)
        {
            if (!ModelState.IsValid)
            {
                return View(model);
            }

            var clinicService = new ClinicService
            {
                Name = model.Name.Trim(),
                DurationMinutes = model.DurationMinutes!.Value,
                Price = model.Price!.Value,
                RequiresVaccinationRecord = model.RequiresVaccinationRecord
            };

            _dbContext.ClinicServices.Add(clinicService);

            try
            {
                await _dbContext.SaveChangesAsync();
            }
            catch(DbUpdateException ex) when(
                ex.InnerException is PostgresException pg &&
                pg.SqlState == PostgresErrorCodes.UniqueViolation &&
                pg.ConstraintName == "IX_ClinicServices_Name")
            {
                ModelState.AddModelError(nameof(model.Name), "This service already exists.");
                return View(model);
            }

            return RedirectToAction(nameof(Index));
        }

        // GET: Clinic Services/Edit/5
        [HttpGet]
        public async Task<IActionResult> Edit([FromRoute] int id)
        {
            var model = await _dbContext.ClinicServices
                .Where(c => c.Id == id)
                .Select( c => new ClinicServiceFormViewModel
                {
                    Name = c.Name,
                    DurationMinutes = c.DurationMinutes,
                    Price = c.Price,
                    IsActive = c.IsActive
                })
                .SingleOrDefaultAsync();

            if(model is null)
            {
                return NotFound();
            }

            return View(model);
        }

        // POST: Clinic Services/Edit/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit([FromRoute] int id, ClinicServiceFormViewModel model)
        {
            var clinicService = await _dbContext.ClinicServices.FindAsync(id);

            if(clinicService is null)
            {
                return NotFound();
            }

            if (!ModelState.IsValid)
            {
                return View(model);
            }

            clinicService.Name = model.Name.Trim();
            clinicService.DurationMinutes = model.DurationMinutes!.Value;
            clinicService.Price = model.Price!.Value;
            clinicService.IsActive = model.IsActive;

            try
            {
                await _dbContext.SaveChangesAsync();
            }
            catch (DbUpdateException ex) when (
                ex.InnerException is PostgresException pg &&
                pg.SqlState == PostgresErrorCodes.UniqueViolation &&
                pg.ConstraintName == "IX_ClinicServices_Name")
            {
                ModelState.AddModelError(nameof(model.Name), "There is already a service with this name.");
                return View(model);
            }

            return RedirectToAction(nameof(Index));
        }
    }
}
