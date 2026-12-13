using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using System.ComponentModel.DataAnnotations;
using VetClinic.Dtos;
using VetClinic.Models;
using VetClinic.Services;

namespace VetClinic.Controllers.Api
{
    [ApiController]
    [Route("api/pets/{petId}/vaccinations")]
    [Authorize(Roles = "Owner")]
    public class VaccinationsController : ControllerBase
    {
        private readonly VaccinationService _vaccinationService;
        private readonly UserManager<User> _userManager;

        public VaccinationsController(
            VaccinationService vaccinationService,
            UserManager<User> userManager)
        {
            _vaccinationService = vaccinationService;
            _userManager = userManager;
        }

        // GET: /api/pets/5/vaccinations
        [HttpGet]
        public async Task<ActionResult<VaccinationHistoryDto>> GetHistory(
            [FromRoute, Range(1, int.MaxValue)] int petId)
        {
            // Obtain the owner's identity from the authenticated session.
            var ownerId = _userManager.GetUserId(User);

            if (ownerId is null)
            {
                return Unauthorized();
            }

            var history = await _vaccinationService
                .GetHistoryForOwnerAsync(petId, ownerId);

            // Avoid disclosing whether another owner's pet exists.
            if (history is null)
            {
                return NotFound();
            }

            return Ok(history);
        }

        // GET: /api/pets/5/vaccinations/schedule
        [HttpGet("schedule")]
        public async Task<ActionResult<VaccinationScheduleDto>> GetSchedule(
            [FromRoute, Range(1, int.MaxValue)] int petId)
        {
            var ownerId = _userManager.GetUserId(User);

            if (ownerId is null)
            {
                return Unauthorized();
            }

            var schedule = await _vaccinationService
                .GetScheduleForOwnerAsync(petId, ownerId);

            if (schedule is null)
            {
                return NotFound();
            }

            return Ok(schedule);
        }
    }
}