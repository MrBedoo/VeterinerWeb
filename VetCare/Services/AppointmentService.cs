using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using VetCare.Data;
using VetCare.Models.Entities;
using VetCare.Models.Enums;

namespace VetCare.Services;

public class AppointmentService(ApplicationDbContext db)
{
    public async Task<(bool Success, string Error, Appointment? Appointment)> CreateAsync(
        string ownerId, int petId, int veterinarianId, int serviceId, DateTime start, string ownerNotes)
    {
        await using IDbContextTransaction transaction =
            await db.Database.BeginTransactionAsync(System.Data.IsolationLevel.Serializable);

        var pet = await db.Pets.SingleOrDefaultAsync(x => x.Id == petId && x.OwnerId == ownerId);
        if (pet is null) return (false, "Bu evcil hayvana randevu oluşturma yetkiniz yok.", null);
        var veterinarian = await db.Veterinarians
            .Include(x => x.VeterinarianServices)
            .Include(x => x.Availabilities)
            .FirstOrDefaultAsync(x => x.Id == veterinarianId);
        var service = await db.Services.FirstOrDefaultAsync(x => x.Id == serviceId);
        if (veterinarian is null || !veterinarian.IsActive)
            return (false, "Veteriner aktif değil.", null);
        if (service is null || !service.IsActive)
            return (false, "Hizmet aktif değil.", null);
        if (!veterinarian.VeterinarianServices.Any(x => x.ServiceId == serviceId))
            return (false, "Veteriner bu hizmeti vermiyor.", null);
        if (start <= DateTime.Now)
            return (false, "Geçmiş tarihe veya saate randevu alınamaz.", null);

        var end = start.AddMinutes(service.DurationMinutes);
        var availabilityError = await ValidateAvailabilityAsync(veterinarian, service, start, end);
        if (availabilityError is not null)
            return (false, availabilityError, null);

        var conflict = await db.Appointments.AnyAsync(x =>
            x.Id != 0 &&
            (x.Status == AppointmentStatus.Pending || x.Status == AppointmentStatus.Approved) &&
            ((x.VeterinarianId == veterinarianId && x.StartDateTime < end && x.EndDateTime > start) ||
             (x.PetId == petId && x.StartDateTime < end && x.EndDateTime > start)));
        if (conflict)
            return (false, "Seçilen zaman başka bir randevu veya aynı hayvanın randevusu ile çakışıyor.", null);

        var appointment = new Appointment
        {
            PetId = petId,
            VeterinarianId = veterinarianId,
            ServiceId = serviceId,
            StartDateTime = start,
            EndDateTime = end,
            DurationMinutes = service.DurationMinutes,
            Price = service.Price,
            Status = AppointmentStatus.Pending,
            OwnerNotes = ownerNotes ?? string.Empty,
            RejectionReason = string.Empty,
            CreatedAt = DateTime.UtcNow
        };
        db.Appointments.Add(appointment);
        await db.SaveChangesAsync();
        await transaction.CommitAsync();
        return (true, string.Empty, appointment);
    }

    public async Task<(bool Success, string Error)> UpdateAsync(
        string ownerId, int appointmentId, int petId, int veterinarianId, int serviceId, DateTime start, string ownerNotes)
    {
        await using var transaction = await db.Database.BeginTransactionAsync(System.Data.IsolationLevel.Serializable);
        var appointment = await db.Appointments
            .Include(x => x.Pet)
            .FirstOrDefaultAsync(x => x.Id == appointmentId);
        if (appointment is null) return (false, "Randevu bulunamadı.");
        if (appointment.Pet.OwnerId != ownerId)
            return (false, "Bu randevuyu düzenleme yetkiniz yok.");
        if (appointment.Status is AppointmentStatus.Rejected or AppointmentStatus.Cancelled or AppointmentStatus.Completed)
            return (false, "Tamamlanan, reddedilen veya iptal edilen randevu düzenlenemez.");

        var veterinarian = await db.Veterinarians.Include(x => x.VeterinarianServices).Include(x => x.Availabilities)
            .FirstOrDefaultAsync(x => x.Id == veterinarianId);
        var service = await db.Services.FirstOrDefaultAsync(x => x.Id == serviceId);
        var pet = await db.Pets.SingleOrDefaultAsync(x => x.Id == petId && x.OwnerId == ownerId);
        if (veterinarian is null || !veterinarian.IsActive || service is null || !service.IsActive ||
            !veterinarian.VeterinarianServices.Any(x => x.ServiceId == serviceId))
            return (false, "Geçerli bir veteriner veya hizmet seçilmedi.");
        if (pet is null || start <= DateTime.Now)
            return (false, "Geçerli bir hayvan ve gelecek tarih seçilmelidir.");

        var end = start.AddMinutes(service.DurationMinutes);
        var availabilityError = await ValidateAvailabilityAsync(veterinarian, service, start, end);
        if (availabilityError is not null) return (false, availabilityError);
        var conflict = await db.Appointments.AnyAsync(x =>
            x.Id != appointmentId &&
            (x.Status == AppointmentStatus.Pending || x.Status == AppointmentStatus.Approved) &&
            ((x.VeterinarianId == veterinarianId && x.StartDateTime < end && x.EndDateTime > start) ||
             (x.PetId == petId && x.StartDateTime < end && x.EndDateTime > start)));
        if (conflict) return (false, "Seçilen zaman çakışıyor.");

        appointment.PetId = petId;
        appointment.VeterinarianId = veterinarianId;
        appointment.ServiceId = serviceId;
        appointment.StartDateTime = start;
        appointment.EndDateTime = end;
        appointment.DurationMinutes = service.DurationMinutes;
        appointment.Price = service.Price;
        appointment.OwnerNotes = ownerNotes ?? string.Empty;
        if (appointment.Status == AppointmentStatus.Approved)
            appointment.Status = AppointmentStatus.Pending;
        await db.SaveChangesAsync();
        await transaction.CommitAsync();
        return (true, string.Empty);
    }

    public async Task<(bool Success, string Error)> ChangeStatusAsync(
        int appointmentId, AppointmentStatus status, string? rejectionReason, string? actorUserId, bool isAdmin)
    {
        var appointment = await db.Appointments
            .Include(x => x.Veterinarian)
            .FirstOrDefaultAsync(x => x.Id == appointmentId);
        if (appointment is null) return (false, "Randevu bulunamadı.");
        if (!isAdmin && appointment.Veterinarian.UserId != actorUserId)
            return (false, "Bu randevu üzerinde işlem yetkiniz yok.");

        var allowed = appointment.Status switch
        {
            AppointmentStatus.Pending => status is AppointmentStatus.Approved or AppointmentStatus.Rejected or AppointmentStatus.Cancelled,
            AppointmentStatus.Approved => status is AppointmentStatus.Cancelled or AppointmentStatus.Completed,
            _ => false
        };
        if (!allowed) return (false, "Bu randevu durumu geçişine izin verilmiyor.");
        if (status == AppointmentStatus.Completed &&
            (appointment.EndDateTime > DateTime.Now || appointment.Status != AppointmentStatus.Approved))
            return (false, "Randevu yalnızca onaylandıktan ve gerçekleşme zamanı geldikten sonra tamamlanabilir.");

        if (status == AppointmentStatus.Approved)
        {
            var end = appointment.EndDateTime;
            var conflict = await db.Appointments.AnyAsync(x =>
                x.Id != appointmentId &&
                (x.Status == AppointmentStatus.Pending || x.Status == AppointmentStatus.Approved) &&
                x.VeterinarianId == appointment.VeterinarianId &&
                x.StartDateTime < end && x.EndDateTime > appointment.StartDateTime);
            if (conflict) return (false, "Randevu başka bir randevu ile çakışıyor.");
        }

        appointment.Status = status;
        appointment.RejectionReason = status == AppointmentStatus.Rejected ? rejectionReason?.Trim() ?? "Belirtilmedi" : string.Empty;
        await db.SaveChangesAsync();
        return (true, string.Empty);
    }

    public async Task<(bool Success, string Error)> CancelOwnerAsync(int appointmentId, string ownerId)
    {
        var appointment = await db.Appointments.Include(x => x.Pet).FirstOrDefaultAsync(x => x.Id == appointmentId);
        if (appointment is null || appointment.Pet.OwnerId != ownerId)
            return (false, "Randevuya erişim yetkiniz yok.");
        if (appointment.Status is AppointmentStatus.Pending or AppointmentStatus.Approved)
        {
            appointment.Status = AppointmentStatus.Cancelled;
            await db.SaveChangesAsync();
            return (true, string.Empty);
        }
        return (false, "Bu randevu iptal edilemez.");
    }

    public async Task<(bool Success, string Error)> DeleteAsync(int appointmentId)
    {
        var appointment = await db.Appointments.Include(x => x.ExaminationNote).FirstOrDefaultAsync(x => x.Id == appointmentId);
        if (appointment is null) return (false, "Randevu bulunamadı.");
        if (appointment.ExaminationNote is not null) return (false, "Muayene kaydı olan randevu silinemez.");
        db.Appointments.Remove(appointment);
        await db.SaveChangesAsync();
        return (true, string.Empty);
    }

    private async Task<string?> ValidateAvailabilityAsync(Veterinarian veterinarian, VetCare.Models.Entities.Service service, DateTime start, DateTime end)
    {
        if (end <= start || end.Date != start.Date) return "Randevu bitiş zamanı geçersiz.";
        var clinic = await db.Clinics.Include(x => x.WorkingHours).SingleAsync(x => x.Id == veterinarian.ClinicId);
        var clinicHours = clinic.WorkingHours.FirstOrDefault(x => x.DayOfWeek == start.DayOfWeek);
        if (clinicHours is null || clinicHours.IsClosed ||
            start.TimeOfDay < clinicHours.StartTime.ToTimeSpan() || end.TimeOfDay > clinicHours.EndTime.ToTimeSpan())
            return "Randevu klinik çalışma saatleri dışında.";

        var vetHours = veterinarian.Availabilities.Where(x => x.DayOfWeek == start.DayOfWeek).ToList();
        if (!vetHours.Any(x => start.TimeOfDay >= x.StartTime.ToTimeSpan() && end.TimeOfDay <= x.EndTime.ToTimeSpan()))
            return "Randevu veterinerin müsaitlik saatleri dışında.";
        return null;
    }
}
