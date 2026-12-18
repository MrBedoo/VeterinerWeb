using System.ComponentModel;
using System.Security.Claims;
using Microsoft.EntityFrameworkCore;
using ModelContextProtocol.Server;
using VetCare.Data;
using VetCare.Services;

namespace VetCare.MCP;

[McpServerToolType]
public sealed class VetCareMcpTools(
    IHttpContextAccessor httpContextAccessor,
    ApplicationDbContext db,
    AvailabilityService availabilityService,
    PetService petService,
    VaccinationService vaccinationService,
    AppointmentService appointmentService)
{
    [McpServerTool(Name = "uygun_saatler"), Description("Aktif hizmet için seçilen tarihteki müsait veterinerleri ve saatleri listeler.")]
    public async Task<object> UygunSaatler(
        [Description("Hizmet ID")] int hizmetId,
        [Description("YYYY-MM-DD biçiminde tarih")] string tarih)
    {
        if (!DateOnly.TryParseExact(tarih, "yyyy-MM-dd", out var date))
            return new { success = false, message = "Tarih YYYY-MM-DD biçiminde olmalıdır." };

        var service = await db.Services.AsNoTracking()
            .FirstOrDefaultAsync(x => x.Id == hizmetId && x.IsActive);
        if (service is null)
            return new { success = false, message = "Aktif hizmet bulunamadı." };

        var links = await db.VeterinarianServices
            .Include(x => x.Veterinarian).ThenInclude(x => x.User)
            .Where(x => x.ServiceId == hizmetId && x.Veterinarian.IsActive)
            .OrderBy(x => x.Veterinarian.User.FirstName)
            .ToListAsync();

        var veterinarians = new List<object>();
        foreach (var link in links)
        {
            var starts = await availabilityService.GetAvailableStartsAsync(
                link.VeterinarianId, hizmetId, date.ToDateTime(TimeOnly.MinValue));
            veterinarians.Add(new
            {
                id = link.VeterinarianId,
                name = $"{link.Veterinarian.User.FirstName} {link.Veterinarian.User.LastName}",
                availableSlots = starts.Select(x => x.ToString("HH:mm")).ToArray()
            });
        }
        return new { success = true, serviceId = hizmetId, date = tarih, durationMinutes = service.DurationMinutes, veterinarians };
    }

    [McpServerTool(Name = "asi_takvimi"), Description("Kimliği doğrulanmış kullanıcıya ait hayvanın aşı geçmişini ve yaklaşan dozlarını listeler.")]
    public async Task<object> AsiTakvimi(
        [Description("Hayvan adı")] string hayvanAdi)
    {
        var userId = CurrentUserId();
        if (userId is null)
            return new { success = false, message = "Kimlik doğrulama gerekli." };
        if (string.IsNullOrWhiteSpace(hayvanAdi))
            return new { success = false, message = "Hayvan adı gereklidir." };

        var pets = await petService.SearchOwnedPetsByNameAsync(userId, hayvanAdi.Trim());
        if (pets.Count == 0)
            return new { success = false, message = "Eşleşen kendi hayvan kaydı bulunamadı." };
        if (pets.Count > 1)
            return new
            {
                success = true,
                selectionRequired = true,
                pets = pets.Select(x => new { id = x.Id, name = x.Name, species = x.Species }).ToArray()
            };

        var pet = pets[0];
        var records = await vaccinationService.GetForPetAsync(pet.Id);
        return new
        {
            success = true,
            pet = new { id = pet.Id, name = pet.Name },
            vaccinations = records.Select(x => new
            {
                vaccineName = x.VaccineName,
                vaccinationDate = x.VaccinationDate.ToString("yyyy-MM-dd"),
                nextDoseDate = x.NextDoseDate?.ToString("yyyy-MM-dd"),
                veterinarianName = $"{x.Veterinarian.User.FirstName} {x.Veterinarian.User.LastName}",
                notes = x.Notes
            }).ToArray()
        };
    }

    [McpServerTool(Name = "randevu_olustur"), Description("Kimliği doğrulanmış kullanıcının hayvanı için gerçek bir randevu kaydı oluşturur.")]
    public async Task<object> RandevuOlustur(
        [Description("Hayvan ID")] int hayvanId,
        [Description("Hizmet ID")] int hizmetId,
        [Description("Veteriner ID")] int veterinerId,
        [Description("YYYY-MM-DD tarih")] string tarih,
        [Description("HH:mm saat")] string saat,
        [Description("İsteğe bağlı randevu notu")] string? not = null)
    {
        var userId = CurrentUserId();
        if (userId is null)
            return new { success = false, message = "Kimlik doğrulama gerekli." };
        if (!DateOnly.TryParseExact(tarih, "yyyy-MM-dd", out var date) ||
            !TimeOnly.TryParseExact(saat, "HH:mm", out var time))
            return new { success = false, message = "Tarih YYYY-MM-DD ve saat HH:mm biçiminde olmalıdır." };

        var result = await appointmentService.CreateAsync(
            userId, hayvanId, veterinerId, hizmetId, date.ToDateTime(time), not ?? string.Empty);
        if (!result.Success)
            return new { success = false, message = result.Error };

        var appointment = result.Appointment!;
        return new
        {
            success = true,
            appointmentId = appointment.Id,
            startDateTime = appointment.StartDateTime.ToString("yyyy-MM-dd HH:mm"),
            endDateTime = appointment.EndDateTime.ToString("yyyy-MM-dd HH:mm"),
            status = appointment.Status.ToString()
        };
    }

    private string? CurrentUserId() =>
        httpContextAccessor.HttpContext?.User.FindFirstValue(ClaimTypes.NameIdentifier);
}
