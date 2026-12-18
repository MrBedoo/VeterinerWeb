using Microsoft.EntityFrameworkCore;
using VetCare.Data;
using VetCare.Models.Entities;

namespace VetCare.Services;

public class VaccinationService(ApplicationDbContext db)
{
    public Task<List<VaccinationRecord>> GetForPetAsync(int petId) =>
        db.VaccinationRecords.Include(x => x.Veterinarian).ThenInclude(x => x.User)
            .Where(x => x.PetId == petId).OrderByDescending(x => x.VaccinationDate).ToListAsync();

    public async Task<(bool Success, string Error)> CreateAsync(
        int petId, int veterinarianId, string vaccineName, DateOnly vaccinationDate,
        DateOnly? nextDoseDate, string notes)
    {
        if (string.IsNullOrWhiteSpace(vaccineName))
            return (false, "Aşı adı zorunlu.");
        if (nextDoseDate.HasValue && nextDoseDate.Value < vaccinationDate)
            return (false, "Sonraki doz tarihi uygulama tarihinden önce olamaz.");
        db.VaccinationRecords.Add(new VaccinationRecord
        {
            PetId = petId,
            VeterinarianId = veterinarianId,
            VaccineName = vaccineName.Trim(),
            VaccinationDate = vaccinationDate,
            NextDoseDate = nextDoseDate,
            Notes = notes?.Trim() ?? string.Empty
        });
        await db.SaveChangesAsync();
        return (true, string.Empty);
    }

    public async Task<(bool Success, string Error)> UpdateAsync(
        int id, int petId, int veterinarianId, string vaccineName, DateOnly vaccinationDate,
        DateOnly? nextDoseDate, string notes)
    {
        var record = await db.VaccinationRecords.FindAsync(id);
        if (record is null) return (false, "Aşı kaydı bulunamadı.");
        if (string.IsNullOrWhiteSpace(vaccineName)) return (false, "Aşı adı zorunlu.");
        if (nextDoseDate.HasValue && nextDoseDate.Value < vaccinationDate)
            return (false, "Sonraki doz tarihi uygulama tarihinden önce olamaz.");
        record.PetId = petId;
        record.VeterinarianId = veterinarianId;
        record.VaccineName = vaccineName.Trim();
        record.VaccinationDate = vaccinationDate;
        record.NextDoseDate = nextDoseDate;
        record.Notes = notes?.Trim() ?? string.Empty;
        await db.SaveChangesAsync();
        return (true, string.Empty);
    }

    public async Task<(bool Success, string Error)> DeleteAsync(int id)
    {
        var record = await db.VaccinationRecords.FindAsync(id);
        if (record is null) return (false, "Aşı kaydı bulunamadı.");
        db.VaccinationRecords.Remove(record);
        await db.SaveChangesAsync();
        return (true, string.Empty);
    }
}
