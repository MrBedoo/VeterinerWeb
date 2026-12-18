using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VetCare.Data;
using VetCare.DTOs;
using VetCare.Models.Entities;
using VetCare.Models.Enums;
using VetCare.Services;

namespace VetCare.Controllers.Api;

[ApiController]
[Route("api/appointments")]
public sealed class AppointmentsController(
    ApplicationDbContext db,
    UserManager<ApplicationUser> userManager,
    AppointmentService appointmentService) : ControllerBase
{
    [HttpPost]
    [Authorize(Roles = "Member")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create([FromBody] AppointmentRequestDto request)
    {
        var user = await userManager.GetUserAsync(User);
        if (user is null) return Unauthorized();

        var start = request.Date.ToDateTime(request.StartTime);
        var result = await appointmentService.CreateAsync(
            user.Id, request.PetId, request.VeterinarianId, request.ServiceId, start, request.Notes);
        if (!result.Success)
        {
            var conflict = result.Error.Contains("çakış", StringComparison.OrdinalIgnoreCase) ||
                           result.Error.Contains("başka", StringComparison.OrdinalIgnoreCase);
            return conflict ? Conflict(new { message = result.Error }) : BadRequest(new { message = result.Error });
        }

        var appointment = await db.Appointments
            .AsNoTracking()
            .Include(x => x.Pet).Include(x => x.Service).Include(x => x.Veterinarian).ThenInclude(x => x.User)
            .SingleAsync(x => x.Id == result.Appointment!.Id);
        var dto = Map(appointment);
        return Created($"/api/appointments/{appointment.Id}", dto);
    }

    [HttpGet("{id:int}")]
    [Authorize]
    public async Task<IActionResult> Get(int id)
    {
        var user = await userManager.GetUserAsync(User);
        if (user is null) return Unauthorized();

        var appointment = await db.Appointments
            .Include(x => x.Pet).Include(x => x.Service).Include(x => x.Veterinarian)
            .ThenInclude(x => x.User)
            .FirstOrDefaultAsync(x => x.Id == id);
        if (appointment is null) return NotFound();

        var isOwner = appointment.Pet.OwnerId == user.Id;
        var isAssignedVeterinarian = appointment.Veterinarian.UserId == user.Id;
        if (!isOwner && !isAssignedVeterinarian && !User.IsInRole("Admin"))
            return NotFound();
        return Ok(Map(appointment));
    }

    private static AppointmentDto Map(Appointment x) => new(
        x.Id, x.PetId, x.Pet.Name, x.ServiceId, x.Service.Name,
        x.VeterinarianId, $"{x.Veterinarian.User.FirstName} {x.Veterinarian.User.LastName}",
        x.StartDateTime, x.EndDateTime, x.Price, x.Status.ToString(), x.OwnerNotes);
}
