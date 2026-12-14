using Microsoft.AspNetCore.Mvc;
using VetClinic.ViewModels;
using VetClinic.Models;
using VetClinic.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Authorization;
using Npgsql;

namespace VetClinic.Controllers
{
    [Authorize(Roles ="Admin")]
    public class SpeciesController : Controller
    {
        private readonly AppDbContext _dbContext;

        public SpeciesController(AppDbContext dbContext)
        {
            _dbContext = dbContext;
        }

        // GET: Species
        // GET: Species
        [HttpGet]
        public async Task<IActionResult> Index()
        {
            // Include inactive species so administrators can reactivate them.
            var model = await _dbContext.Species
                .OrderBy(s => s.Name)
                .Select(s => new SpeciesListItemViewModel
                {
                    Id = s.Id,
                    Name = s.Name,
                    IsActive = s.IsActive
                })
                .ToListAsync();

            return View(model);
        }

        // GET: Species/Create
        public IActionResult Create()
        {
            return View();
        }

        // POST: Species/Create
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(SpeciesCreateViewModel model)
        {
            if (!ModelState.IsValid)
            {
                return View(model);
            }

            var species = new Species
            {
                Name = model.Name.Trim()
            };

            _dbContext.Species.Add(species);

            try
            {
                await _dbContext.SaveChangesAsync();
            }
            catch(DbUpdateException ex) when(
                ex.InnerException is PostgresException pg &&
                pg.SqlState == PostgresErrorCodes.UniqueViolation &&
                pg.ConstraintName == "IX_Species_Name")
            {
                ModelState.AddModelError(nameof(model.Name), "This species already exists.");
                return View(model);
            }

            return RedirectToAction(nameof(Index));
        }



        // GET: Species/Edit/5
        [HttpGet]
        public async Task<IActionResult> Edit([FromRoute] int id)
        {
            var model = await _dbContext.Species
                .Where(s => s.Id == id)
                .Select(s => new SpeciesEditViewModel
                {
                    Name = s.Name,
                    IsActive = s.IsActive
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
        public async Task<IActionResult> Edit([FromRoute] int id, SpeciesEditViewModel model)
        {
            var species = await _dbContext.Species.FindAsync(id);

            if (species is null)
            {
                return NotFound();
            }

            if (!ModelState.IsValid)
            {
                model.Name = species.Name;
                return View(model);
            }

            species.IsActive = model.IsActive;
            await _dbContext.SaveChangesAsync();

            return RedirectToAction(nameof(Index));
        }
    }
}
