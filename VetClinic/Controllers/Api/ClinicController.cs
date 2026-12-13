using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VetClinic.Dtos;
using VetClinic.Services;

namespace VetClinic.Controllers.Api
{
    [ApiController]
    //[Route("api/[controller]")]
    [Route("api")]
    [AllowAnonymous]
    public class ClinicController : ControllerBase
    {
        private readonly DashboardService _dashboardService;

        public ClinicController(DashboardService dashboardService)
        {
            _dashboardService = dashboardService;
        }

        // GET: /api/clinic-services
        [HttpGet("clinic-services")]
        public async Task<ActionResult<IReadOnlyList<DashboardClinicServiceDto>>>
            GetClinicServices()
        {
            // Only services currently available for booking are returned.
            var services = await _dashboardService.ListActiveServicesAsync();

            return Ok(services);
        }

        // GET: /api/opening-hours
        [HttpGet("opening-hours")]
        public async Task<ActionResult<IReadOnlyList<DashboardOpeningHoursDto>>>
            GetOpeningHours()
        {
            // A weekday may contain multiple opening intervals.
            var openingHours = await _dashboardService.ListOpeningHoursAsync();

            return Ok(openingHours);
        }
    }
}