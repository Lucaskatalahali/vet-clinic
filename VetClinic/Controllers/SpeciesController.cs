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
        public async Task<IActionResult> Index()
        {
            var speciesList = await _dbContext.Species
                .AsNoTracking()
                .OrderBy(s => s.Name)
                .ToListAsync();
            return View(speciesList);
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

        //Post: Species/Edit/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit([FromRoute] int id, SpeciesEditViewModel model)
        {
            if(!ModelState.IsValid)
            {
                return View(model);
            }

            var species = await _dbContext.Species.FindAsync(id);

            if(species is null)
            {
                return NotFound();
            }

            species.Name = model.Name.Trim();
            species.IsActive = model.IsActive;

            try
            {
                await _dbContext.SaveChangesAsync();
            }
            catch (DbUpdateException ex) when (
                ex.InnerException is PostgresException pg &&
                pg.SqlState == PostgresErrorCodes.UniqueViolation &&
                pg.ConstraintName == "IX_Species_Name")
            {
                ModelState.AddModelError(nameof(model.Name), "This species already exists.");
                return View(model);
            }

            return RedirectToAction(nameof(Index));
        }
    }
}
