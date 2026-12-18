using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using VetCare.Data;
using VetCare.Models.Entities;
using VetCare.Models.Enums;
using VetCare.Services;
using VetCare.ViewModels;

namespace VetCare.Controllers;

[Authorize(Roles = "Member")]
public class AppointmentsController(
    ApplicationDbContext db,
    UserManager<ApplicationUser> userManager,
    AppointmentService appointmentService,
    AvailabilityService availabilityService) : Controller
{
    private async Task<string> OwnerIdAsync() => (await userManager.GetUserAsync(User))!.Id;

    public async Task<IActionResult> Index()
    {
        var ownerId = await OwnerIdAsync();
        var items = await db.Appointments
            .Include(x => x.Pet).Include(x => x.Veterinarian).ThenInclude(x => x.User)
            .Include(x => x.Service)
            .Where(x => x.Pet.OwnerId == ownerId)
            .OrderByDescending(x => x.StartDateTime).ToListAsync();
        return View(items);
    }

    public async Task<IActionResult> Details(int id)
    {
        var ownerId = await OwnerIdAsync();
        var item = await db.Appointments.Include(x => x.Pet).Include(x => x.Veterinarian).ThenInclude(x => x.User)
            .Include(x => x.Service).Include(x => x.ExaminationNote)
            .SingleOrDefaultAsync(x => x.Id == id && x.Pet.OwnerId == ownerId);
        return item is null ? Forbid() : View(item);
    }

    public async Task<IActionResult> Create()
    {
        var ownerId = await OwnerIdAsync();
        var model = new AppointmentFormViewModel
        {
            Pets = await db.Pets.Where(x => x.OwnerId == ownerId).OrderBy(x => x.Name)
                .Select(x => new SelectListItem(x.Name, x.Id.ToString())).ToListAsync(),
            Services = await db.Services.Where(x => x.IsActive).OrderBy(x => x.Name)
                .Select(x => new SelectListItem($"{x.Name} - {x.Price:C0}", x.Id.ToString())).ToListAsync()
        };
        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(AppointmentFormViewModel model)
    {
        await PopulateListsAsync(model);
        if (!ModelState.IsValid || !model.StartDateTime.HasValue)
            return View(model);
        var result = await appointmentService.CreateAsync(
            await OwnerIdAsync(), model.PetId, model.VeterinarianId, model.ServiceId,
            model.StartDateTime.Value, model.OwnerNotes ?? string.Empty);
        if (!result.Success) { ModelState.AddModelError(string.Empty, result.Error); return View(model); }
        TempData["Success"] = "Randevu oluşturuldu. Durum: Bekliyor.";
        return RedirectToAction(nameof(Index));
    }

    public async Task<IActionResult> Edit(int id)
    {
        var ownerId = await OwnerIdAsync();
        var item = await db.Appointments.SingleOrDefaultAsync(x => x.Id == id && x.Pet.OwnerId == ownerId);
        if (item is null) return NotFound();
        if (item.Status is not (AppointmentStatus.Pending or AppointmentStatus.Approved))
            return RedirectToAction(nameof(Details), new { id });
        var model = new AppointmentFormViewModel
        {
            Id = id, PetId = item.PetId, ServiceId = item.ServiceId, VeterinarianId = item.VeterinarianId,
            StartDateTime = item.StartDateTime, OwnerNotes = item.OwnerNotes
        };
        await PopulateListsAsync(model);
        return View("Create", model);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit([FromRoute] int id, AppointmentFormViewModel model)
    {
        var ownerId = await OwnerIdAsync();
        if (!await db.Appointments.AnyAsync(x => x.Id == id && x.Pet.OwnerId == ownerId))
            return NotFound();
        model.Id = id;
        if (ModelState.IsValid && model.StartDateTime is DateTime start)
        {
            var result = await appointmentService.UpdateAsync(ownerId, id, model.PetId,
                model.VeterinarianId, model.ServiceId, start, model.OwnerNotes ?? string.Empty);
            if (result.Success)
            {
                TempData["Success"] = "Randevu güncellendi ve onay bekliyor.";
                return RedirectToAction(nameof(Index));
            }
            ModelState.AddModelError(string.Empty, result.Error);
        }
        await PopulateListsAsync(model);
        return View("Create", model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Cancel(int id)
    {
        var result = await appointmentService.CancelOwnerAsync(id, await OwnerIdAsync());
        TempData[result.Success ? "Success" : "Error"] = result.Success ? "Randevu iptal edildi." : result.Error;
        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public async Task<IActionResult> Veterinarians(int serviceId)
    {
        var items = await db.VeterinarianServices.Include(x => x.Veterinarian).ThenInclude(x => x.User)
            .Where(x => x.ServiceId == serviceId && x.Veterinarian.IsActive)
            .Select(x => new { id = x.VeterinarianId, name = x.Veterinarian.User.FirstName + " " + x.Veterinarian.User.LastName })
            .ToListAsync();
        return Json(items);
    }

    [HttpGet]
    public async Task<IActionResult> Times(int veterinarianId, int serviceId, DateTime date)
    {
        var starts = await availabilityService.GetAvailableStartsAsync(veterinarianId, serviceId, date);
        return Json(starts.Select(x => new { value = x.ToString("yyyy-MM-ddTHH:mm"), text = x.ToString("dd.MM.yyyy HH:mm") }));
    }

    private async Task PopulateListsAsync(AppointmentFormViewModel model)
    {
        var ownerId = await OwnerIdAsync();
        model.Pets = await db.Pets.Where(x => x.OwnerId == ownerId).Select(x => new SelectListItem(x.Name, x.Id.ToString())).ToListAsync();
        model.Services = await db.Services.Where(x => x.IsActive).Select(x => new SelectListItem(x.Name, x.Id.ToString())).ToListAsync();
        model.Veterinarians = await db.VeterinarianServices.Where(x => x.ServiceId == model.ServiceId && x.Veterinarian.IsActive)
            .Select(x => new SelectListItem(x.Veterinarian.User.FirstName + " " + x.Veterinarian.User.LastName, x.VeterinarianId.ToString())).ToListAsync();
        if (model.ServiceId > 0)
        {
            var service = await db.Services.FindAsync(model.ServiceId);
            if (service is not null)
            {
                model.DurationText = $"{service.DurationMinutes} dakika";
                model.Price = service.Price;
            }
        }
    }
}
