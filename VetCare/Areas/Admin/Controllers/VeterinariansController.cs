using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using VetCare.Data;
using VetCare.Models.Entities;
using VetCare.ViewModels;

namespace VetCare.Areas.Admin.Controllers;

[Area("Admin")]
[Authorize(Roles="Admin")]
public class VeterinariansController(ApplicationDbContext db,UserManager<ApplicationUser> users, VetCare.Services.AvailabilityService availability):Controller
{
    public async Task<IActionResult> Index()=>View(await db.Veterinarians.Include(x=>x.User).Include(x=>x.VeterinarianServices).ThenInclude(x=>x.Service).OrderBy(x=>x.User.FirstName).ToListAsync());
    public async Task<IActionResult> Details(int id)
    {
        var vet=await db.Veterinarians.Include(x=>x.User).Include(x=>x.VeterinarianSpecialties).ThenInclude(x=>x.Specialty).Include(x=>x.VeterinarianServices).ThenInclude(x=>x.Service).Include(x=>x.Availabilities).FirstOrDefaultAsync(x=>x.Id==id);
        return vet is null?NotFound():View(vet);
    }
    public async Task<IActionResult> Create()
    {
        ViewBag.Specialties=await db.Specialties.Select(x=>new SelectListItem(x.Name,x.Id.ToString())).ToListAsync();
        ViewBag.Services=await db.Services.Where(x=>x.IsActive).Select(x=>new SelectListItem(x.Name,x.Id.ToString())).ToListAsync();
        return View(new VeterinarianFormViewModel());
    }
    [HttpPost][ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(VeterinarianFormViewModel model)
    {
        if(!ModelState.IsValid) return await CreateView(model);
        var user=await users.FindByEmailAsync(model.Email);
        if(user is null)
        {
            user=new ApplicationUser{UserName=model.Email,Email=model.Email,EmailConfirmed=true,FirstName=model.FirstName,LastName=model.LastName};
            var password="Vet"+Guid.NewGuid().ToString("N")[..10]+"!";
            var created=await users.CreateAsync(user,password);
            if(!created.Succeeded){ModelState.AddModelError("",string.Join(" ",created.Errors.Select(x=>x.Description)));return await CreateView(model);}
            await users.AddToRoleAsync(user,"Veterinarian");
        }
        else if(!await users.IsInRoleAsync(user,"Veterinarian")) await users.AddToRoleAsync(user,"Veterinarian");
        if(await db.Veterinarians.AnyAsync(x=>x.UserId==user.Id)){ModelState.AddModelError("", "Bu kullanıcı zaten veteriner.");return await CreateView(model);}
        var clinic=await db.Clinics.FirstAsync();
        var vet=new Models.Entities.Veterinarian{UserId=user.Id,ClinicId=clinic.Id,Biography=model.Biography.Trim(),IsActive=model.IsActive};
        db.Veterinarians.Add(vet);await db.SaveChangesAsync();
        await SetLinks(vet,model.SpecialtyIds,model.ServiceIds);
        TempData["Success"]="Veteriner oluşturuldu.";return RedirectToAction(nameof(Index));
    }
    private async Task<IActionResult> CreateView(VeterinarianFormViewModel model)
    {
        ViewBag.Specialties=await db.Specialties.Select(x=>new SelectListItem(x.Name,x.Id.ToString())).ToListAsync();
        ViewBag.Services=await db.Services.Where(x=>x.IsActive).Select(x=>new SelectListItem(x.Name,x.Id.ToString())).ToListAsync();return View("Create",model);
    }
    public async Task<IActionResult> Edit(int id)
    {
        var vet=await db.Veterinarians.Include(x=>x.User).Include(x=>x.VeterinarianSpecialties).Include(x=>x.VeterinarianServices).FirstOrDefaultAsync(x=>x.Id==id);
        if(vet is null)return NotFound();
        ViewBag.Specialties=await db.Specialties.Select(x=>new SelectListItem(x.Name,x.Id.ToString())).ToListAsync();
        ViewBag.Services=await db.Services.Where(x=>x.IsActive).Select(x=>new SelectListItem(x.Name,x.Id.ToString())).ToListAsync();
        return View(new VeterinarianFormViewModel{Id=vet.Id,Email=vet.User.Email!,FirstName=vet.User.FirstName,LastName=vet.User.LastName,Biography=vet.Biography,IsActive=vet.IsActive,SpecialtyIds=vet.VeterinarianSpecialties.Select(x=>x.SpecialtyId).ToList(),ServiceIds=vet.VeterinarianServices.Select(x=>x.ServiceId).ToList()});
    }
    [HttpPost][ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(VeterinarianFormViewModel model)
    {
        var vet=await db.Veterinarians.Include(x=>x.User).Include(x=>x.VeterinarianSpecialties).Include(x=>x.VeterinarianServices).FirstOrDefaultAsync(x=>x.Id==model.Id);
        if(vet is null)return NotFound();if(!ModelState.IsValid)return await Edit(model.Id);
        vet.Biography=model.Biography.Trim();vet.IsActive=model.IsActive;
        vet.User.FirstName=model.FirstName;vet.User.LastName=model.LastName;
        await users.UpdateAsync(vet.User);
        db.VeterinarianSpecialties.RemoveRange(vet.VeterinarianSpecialties);
        db.VeterinarianServices.RemoveRange(vet.VeterinarianServices);
        await db.SaveChangesAsync();await SetLinks(vet,model.SpecialtyIds,model.ServiceIds);
        TempData["Success"]="Veteriner güncellendi.";return RedirectToAction(nameof(Index));
    }
    [HttpPost][ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id)
    {
        var vet=await db.Veterinarians.Include(x=>x.Appointments).FirstOrDefaultAsync(x=>x.Id==id);if(vet is null)return NotFound();
        if(vet.Appointments.Count>0){vet.IsActive=false;await db.SaveChangesAsync();TempData["Error"]="İlişkili randevu bulunduğu için veteriner pasifleştirildi.";}
        else{db.Veterinarians.Remove(vet);await db.SaveChangesAsync();TempData["Success"]="Veteriner silindi.";}
        return RedirectToAction(nameof(Index));
    }
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> SaveHours(int id, int? rangeId, DayOfWeek? day, TimeOnly? start, TimeOnly? end)
    {
        var error = "Gün, başlangıç ve bitiş saatlerini girin.";
        if (ModelState.IsValid && day.HasValue && start.HasValue && end.HasValue)
        {
            error = await availability.ChangeHoursAsync(id, rangeId, (day.Value, start.Value, end.Value));
        }
        TempData["ScheduleMessage"] = error ?? "Çalışma saatleri kaydedildi.";
        return RedirectToAction(nameof(Details), new { id });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> RemoveHours(int id, int rangeId)
    {
        var error = await availability.ChangeHoursAsync(id, rangeId, null);
        TempData["ScheduleMessage"] = error ?? "Çalışma aralığı kaldırıldı.";
        return RedirectToAction(nameof(Details), new { id });
    }

    private async Task SetLinks(Models.Entities.Veterinarian vet,IEnumerable<int> specialties,IEnumerable<int> services)
    {
        foreach(var id in specialties.Distinct())db.VeterinarianSpecialties.Add(new VeterinarianSpecialty{VeterinarianId=vet.Id,SpecialtyId=id});
        foreach(var id in services.Distinct())db.VeterinarianServices.Add(new VeterinarianService{VeterinarianId=vet.Id,ServiceId=id});
        await db.SaveChangesAsync();
    }
}
