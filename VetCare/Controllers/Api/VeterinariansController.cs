using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VetCare.Data;
using VetCare.DTOs;

namespace VetCare.Controllers.Api;

[ApiController]
[Route("api/veterinarians")]
public sealed class VeterinariansController(ApplicationDbContext db) : ControllerBase
{
    [HttpGet]
    [AllowAnonymous]
    public async Task<IActionResult> Get([FromQuery] int? serviceId, [FromQuery] int? specialtyId)
    {
        var query = db.Veterinarians
            .Where(x => x.IsActive)
            .Include(x => x.User)
            .Include(x => x.VeterinarianServices)
            .Include(x => x.VeterinarianSpecialties)
            .ThenInclude(x => x.Specialty)
            .AsQueryable();

        if (serviceId.HasValue)
            query = query.Where(x => x.VeterinarianServices.Any(vs => vs.ServiceId == serviceId.Value));
        if (specialtyId.HasValue)
            query = query.Where(x => x.VeterinarianSpecialties.Any(vs => vs.SpecialtyId == specialtyId.Value));

        var items = await query
            .OrderBy(x => x.User.FirstName).ThenBy(x => x.User.LastName)
            .Select(x => new VeterinarianDto(
                x.Id,
                x.User.FirstName + " " + x.User.LastName,
                x.VeterinarianSpecialties.Select(vs => vs.Specialty.Name).OrderBy(n => n).ToList()))
            .ToListAsync();
        return Ok(items);
    }
}
