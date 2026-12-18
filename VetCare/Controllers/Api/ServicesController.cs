using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VetCare.Data;
using VetCare.DTOs;

namespace VetCare.Controllers.Api;

[ApiController]
[Route("api/services")]
public sealed class ServicesController(ApplicationDbContext db) : ControllerBase
{
    [HttpGet]
    [AllowAnonymous]
    public async Task<IActionResult> Get()
    {
        var items = await db.Services
            .Where(x => x.IsActive)
            .OrderBy(x => x.Name)
            .Select(x => new ServiceDto(x.Id, x.Name, x.DurationMinutes, x.Price))
            .ToListAsync();
        return Ok(items);
    }
}
