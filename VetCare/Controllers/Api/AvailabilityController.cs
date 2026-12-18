using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VetCare.Data;
using VetCare.DTOs;
using VetCare.Services;

namespace VetCare.Controllers.Api;

[ApiController]
[Route("api/availability")]
public sealed class AvailabilityController(ApplicationDbContext db, AvailabilityService availabilityService) : ControllerBase
{
    [HttpGet]
    [AllowAnonymous]
    public async Task<IActionResult> Get([FromQuery] int serviceId, [FromQuery] DateOnly date, [FromQuery] int? veterinarianId, [FromQuery] int? appointmentId = null)
    {
        var service = await db.Services.AsNoTracking().FirstOrDefaultAsync(x => x.Id == serviceId && x.IsActive);
        if (service is null) return NotFound(new { message = "Aktif hizmet bulunamadı." });
        if (date == default) return BadRequest(new { message = "Geçerli bir tarih belirtilmelidir." });

        if (appointmentId.HasValue)
        {
            var userId = User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value;
            if (userId is null || !await db.Appointments.AnyAsync(x => x.Id == appointmentId && x.Pet.OwnerId == userId))
                return NotFound();
        }

        var veterinarianQuery = db.VeterinarianServices
            .Include(x => x.Veterinarian).ThenInclude(x => x.User)
            .Where(x => x.ServiceId == serviceId && x.Veterinarian.IsActive);
        if (veterinarianId.HasValue)
            veterinarianQuery = veterinarianQuery.Where(x => x.VeterinarianId == veterinarianId.Value);

        var veterinarians = await veterinarianQuery
            .OrderBy(x => x.Veterinarian.User.FirstName)
            .ThenBy(x => x.Veterinarian.User.LastName)
            .ToListAsync();

        var list = new List<AvailableVeterinarianDto>();
        foreach (var link in veterinarians)
        {
            var starts = await availabilityService.GetAvailableStartsAsync(link.VeterinarianId, serviceId, date.ToDateTime(TimeOnly.MinValue), appointmentId);
            list.Add(new AvailableVeterinarianDto(
                link.VeterinarianId,
                $"{link.Veterinarian.User.FirstName} {link.Veterinarian.User.LastName}",
                starts.Select(x => x.ToString("HH:mm")).ToList()));
        }

        return Ok(new AvailabilityDto(serviceId, date.ToString("yyyy-MM-dd"), service.DurationMinutes, list));
    }
}
