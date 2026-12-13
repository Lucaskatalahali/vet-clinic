using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VetClinic.Dtos;
using VetClinic.Services;

namespace VetClinic.Controllers.Api
{
    [ApiController]
    [Route("api/reports")]
    [Authorize(Roles = "Admin")]
    public class ReportsController : ControllerBase
    {
        private readonly ReportService _reportService;

        public ReportsController(ReportService reportService)
        {
            _reportService = reportService;
        }

        // GET: /api/reports/revenue
        [HttpGet("revenue")]
        public async Task<ActionResult<RevenueReportDto>> GetRevenue(
            [FromQuery] DateOnly? startDate = null,
            [FromQuery] DateOnly? endDate = null)
        {
            // Reject invalid reporting periods.
            if (startDate.HasValue &&
                endDate.HasValue &&
                startDate.Value > endDate.Value)
            {
                ModelState.AddModelError(
                    nameof(endDate),
                    "End date must be equal to or later than start date.");

                return ValidationProblem(ModelState);
            }

            var report = await _reportService.GetRevenueAsync(
                startDate,
                endDate);

            return Ok(report);
        }
    }
}