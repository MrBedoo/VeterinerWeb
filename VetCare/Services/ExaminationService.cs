using Microsoft.EntityFrameworkCore;
using VetCare.Data;
using VetCare.Models.Entities;
using VetCare.Models.Enums;

namespace VetCare.Services;

public class ExaminationService(ApplicationDbContext db)
{
    public async Task<(bool Success, string Error)> CreateAsync(
        int appointmentId, string veterinarianUserId, string symptoms,
        string diagnosis, string treatment, string recommendations)
    {
        var appointment = await db.Appointments
            .Include(x => x.Veterinarian)
            .Include(x => x.ExaminationNote)
            .FirstOrDefaultAsync(x => x.Id == appointmentId);
        if (appointment is null) return (false, "Randevu bulunamadı.");
        if (appointment.Veterinarian.UserId != veterinarianUserId)
            return (false, "Bu randevu için muayene notu ekleme yetkiniz yok.");
        if (appointment.Status != AppointmentStatus.Completed)
            return (false, "Muayene notu yalnızca tamamlanmış randevu için oluşturulabilir.");
        if (appointment.ExaminationNote is not null)
            return (false, "Bu randevu için zaten muayene kaydı var.");
        if (string.IsNullOrWhiteSpace(diagnosis))
            return (false, "Teşhis alanı zorunlu.");

        db.ExaminationNotes.Add(new ExaminationNote
        {
            AppointmentId = appointmentId,
            Symptoms = symptoms?.Trim() ?? string.Empty,
            Diagnosis = diagnosis.Trim(),
            Treatment = treatment?.Trim() ?? string.Empty,
            Recommendations = recommendations?.Trim() ?? string.Empty
        });
        await db.SaveChangesAsync();
        return (true, string.Empty);
    }

    public async Task<(bool Success, string Error)> UpdateAsync(
        int id, string veterinarianUserId, string symptoms, string diagnosis,
        string treatment, string recommendations)
    {
        var note = await db.ExaminationNotes.Include(x => x.Appointment).ThenInclude(x => x.Veterinarian)
            .FirstOrDefaultAsync(x => x.Id == id);
        if (note is null) return (false, "Muayene kaydı bulunamadı.");
        if (note.Appointment.Veterinarian.UserId != veterinarianUserId)
            return (false, "Bu muayene kaydını düzenleme yetkiniz yok.");
        if (string.IsNullOrWhiteSpace(diagnosis)) return (false, "Teşhis alanı zorunlu.");
        note.Symptoms = symptoms?.Trim() ?? string.Empty;
        note.Diagnosis = diagnosis.Trim();
        note.Treatment = treatment?.Trim() ?? string.Empty;
        note.Recommendations = recommendations?.Trim() ?? string.Empty;
        await db.SaveChangesAsync();
        return (true, string.Empty);
    }
}
