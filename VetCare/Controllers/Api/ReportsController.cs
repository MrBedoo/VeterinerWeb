using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VetCare.Services;

namespace VetCare.Controllers.Api;

[ApiController]
[Route("api/reports")]
public sealed class ReportsController(ReportService reportService) : ControllerBase
{
    [HttpGet("services")]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> Services([FromQuery] DateOnly from, [FromQuery] DateOnly to)
    {
        if (from == default || to == default || to < from)
            return BadRequest(new { message = "Geçerli from ve to tarih aralığı belirtilmelidir." });

        var report = await reportService.GetServicesReportAsync(from, to);
        return Ok(report);
    }
}
