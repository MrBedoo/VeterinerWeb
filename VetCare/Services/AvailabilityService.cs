using Microsoft.EntityFrameworkCore;
using VetCare.Data;
using VetCare.Models.Enums;

namespace VetCare.Services;

public class AvailabilityService(ApplicationDbContext db)
{
    public async Task<string?> ChangeHoursAsync(int veterinarianId, int? rangeId,
        (DayOfWeek Day, TimeOnly Start, TimeOnly End)? replacement)
    {
        await using var transaction = await db.Database.BeginTransactionAsync();
        if (!await db.Veterinarians.AnyAsync(x => x.Id == veterinarianId))
            return "Veteriner bulunamadı.";
        var ranges = await db.VeterinarianAvailabilities.Where(x => x.VeterinarianId == veterinarianId).ToListAsync();
        var current = ranges.SingleOrDefault(x => x.Id == rangeId);
        if ((rangeId.HasValue || replacement is null) && current is null)
            return "Çalışma aralığı bulunamadı.";

        if (replacement is { } hours)
        {
            if (!Enum.IsDefined(hours.Day) || hours.Start >= hours.End)
                return "Geçerli bir gün seçin. Bitiş saati başlangıçtan sonra olmalı.";
            if (ranges.Any(x => x.Id != rangeId && x.DayOfWeek == hours.Day &&
                                x.StartTime < hours.End && hours.Start < x.EndTime))
                return "Bu saatler başka bir çalışma aralığıyla çakışıyor.";
        }

        if (current is not null)
        {
            var bookings = await db.Appointments.Where(x => x.VeterinarianId == veterinarianId &&
                x.EndDateTime > DateTime.Now && (x.Status == AppointmentStatus.Pending || x.Status == AppointmentStatus.Approved))
                .Select(x => new { x.StartDateTime, x.EndDateTime }).ToListAsync();
            foreach (var booking in bookings)
            {
                var day = booking.StartDateTime.DayOfWeek;
                var start = TimeOnly.FromDateTime(booking.StartDateTime);
                var end = TimeOnly.FromDateTime(booking.EndDateTime);
                if (current.DayOfWeek != day || current.StartTime > start || current.EndTime < end) continue;
                if (replacement is { } next && next.Day == day && next.Start <= start && next.End >= end) continue;
                if (!ranges.Any(x => x.Id != rangeId && x.DayOfWeek == day && x.StartTime <= start && x.EndTime >= end))
                    return "Bu aralıkta bekleyen veya onaylanmış bir randevu var.";
            }
        }

        if (replacement is { } value)
        {
            var range = current ?? db.VeterinarianAvailabilities.Add(new() { VeterinarianId = veterinarianId }).Entity;
            range.DayOfWeek = value.Day;
            range.StartTime = value.Start;
            range.EndTime = value.End;
        }
        else
        {
            db.VeterinarianAvailabilities.Remove(current!);
        }
        await db.SaveChangesAsync();
        await transaction.CommitAsync();
        return null;
    }

    public async Task<IReadOnlyList<DateTime>> GetAvailableStartsAsync(int veterinarianId, int serviceId, DateTime date, int? excludedAppointmentId = null)
    {
        var veterinarian = await db.Veterinarians
            .Include(x => x.Availabilities)
            .Include(x => x.VeterinarianServices)
            .FirstOrDefaultAsync(x => x.Id == veterinarianId);
        var service = await db.Services.FirstOrDefaultAsync(x => x.Id == serviceId);
        if (veterinarian is null || !veterinarian.IsActive || service is null || !service.IsActive ||
            !veterinarian.VeterinarianServices.Any(x => x.ServiceId == serviceId))
        {
            return [];
        }

        var clinic = await db.Clinics
            .Include(x => x.WorkingHours)
            .SingleAsync(x => x.Id == veterinarian.ClinicId);
        var clinicHours = clinic.WorkingHours.FirstOrDefault(x => x.DayOfWeek == date.DayOfWeek);
        if (clinicHours is null || clinicHours.IsClosed)
        {
            return [];
        }

        var vetHours = veterinarian.Availabilities.Where(x => x.DayOfWeek == date.DayOfWeek).ToList();
        var dayStart = date.Date;
        var dayEnd = dayStart.AddDays(1);
        var blocked = await db.Appointments
            .Where(x => x.VeterinarianId == veterinarianId &&
                        (!excludedAppointmentId.HasValue || x.Id != excludedAppointmentId.Value) &&
                        x.StartDateTime < dayEnd && x.EndDateTime > dayStart &&
                        (x.Status == AppointmentStatus.Pending || x.Status == AppointmentStatus.Approved))
            .ToListAsync();

        var result = new List<DateTime>();
        foreach (var vetRange in vetHours)
        {
            var start = dayStart.Add(vetRange.StartTime.ToTimeSpan());
            var end = dayStart.Add(vetRange.EndTime.ToTimeSpan());
            var clinicStart = dayStart.Add(clinicHours.StartTime.ToTimeSpan());
            var clinicEnd = dayStart.Add(clinicHours.EndTime.ToTimeSpan());
            start = start < clinicStart ? clinicStart : start;
            end = end > clinicEnd ? clinicEnd : end;

            while (start.AddMinutes(service.DurationMinutes) <= end)
            {
                var requestedEnd = start.AddMinutes(service.DurationMinutes);
                if (start > DateTime.Now &&
                    !blocked.Any(x => x.StartDateTime < requestedEnd && x.EndDateTime > start))
                {
                    result.Add(start);
                }
                start = start.AddMinutes(15);
            }
        }

        return result.Distinct().OrderBy(x => x).ToList();
    }
}
