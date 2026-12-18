using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VetCare.Data;
using VetCare.Models.Entities;
using VetCare.ViewModels;

namespace VetCare.Areas.Admin.Controllers;

[Area("Admin")]
[Authorize(Roles = "Admin")]
public class ServicesController(ApplicationDbContext db) : Controller
{
    public async Task<IActionResult> Index() =>
        View(await db.Services.Include(x => x.Clinic).OrderBy(x => x.Name).ToListAsync());

    public async Task<IActionResult> Details(int id)
    {
        var item = await db.Services.Include(x => x.Clinic).FirstOrDefaultAsync(x => x.Id == id);
        return item is null ? NotFound() : View(item);
    }

    public IActionResult Create() => View(new ServiceFormViewModel());

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(ServiceFormViewModel model)
    {
        if (!ModelState.IsValid) return View(model);
        var clinic = await db.Clinics.FirstAsync();
        db.Services.Add(new VetCare.Models.Entities.Service
        {
            ClinicId = clinic.Id, Name = model.Name.Trim(), Description = model.Description.Trim(),
            DurationMinutes = model.DurationMinutes, Price = model.Price, IsActive = model.IsActive
        });
        await db.SaveChangesAsync();
        TempData["Success"] = "Hizmet oluşturuldu.";
        return RedirectToAction(nameof(Index));
    }

    public async Task<IActionResult> Edit(int id)
    {
        var item = await db.Services.FindAsync(id);
        if (item is null) return NotFound();
        return View(new ServiceFormViewModel
        { Id=item.Id, Name=item.Name, Description=item.Description, DurationMinutes=item.DurationMinutes, Price=item.Price, IsActive=item.IsActive });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(ServiceFormViewModel model)
    {
        if (!ModelState.IsValid) return View(model);
        var item = await db.Services.FindAsync(model.Id);
        if (item is null) return NotFound();
        item.Name=model.Name.Trim(); item.Description=model.Description.Trim();
        item.DurationMinutes=model.DurationMinutes; item.Price=model.Price; item.IsActive=model.IsActive;
        await db.SaveChangesAsync();
        TempData["Success"]="Hizmet güncellendi.";
        return RedirectToAction(nameof(Index));
    }

    public async Task<IActionResult> Delete(int id)
    {
        var item = await db.Services.FirstOrDefaultAsync(x => x.Id == id);
        return item is null ? NotFound() : View(item);
    }

    [HttpPost, ActionName("Delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var item = await db.Services.Include(x => x.Appointments).Include(x => x.VeterinarianServices).FirstOrDefaultAsync(x => x.Id == id);
        if (item is null) return NotFound();
        if (item.Appointments.Count > 0 || item.VeterinarianServices.Count > 0)
        {
            item.IsActive=false;
            await db.SaveChangesAsync();
            TempData["Error"]="İlişkili kayıt bulunduğu için hizmet pasifleştirildi.";
        }
        else
        {
            db.Services.Remove(item);
            await db.SaveChangesAsync();
            TempData["Success"]="Hizmet silindi.";
        }
        return RedirectToAction(nameof(Index));
    }
}
