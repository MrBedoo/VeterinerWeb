using Microsoft.EntityFrameworkCore;
using VetCare.Data;
using VetCare.DTOs;
using VetCare.Models.Enums;

namespace VetCare.Services;

public class ReportService(ApplicationDbContext db)
{
    public async Task<IReadOnlyList<ServiceReportDto>> GetServicesReportAsync(DateOnly from, DateOnly to)
    {
        var start = from.ToDateTime(TimeOnly.MinValue);
        var end = to.ToDateTime(TimeOnly.MaxValue);
        var appointments = await db.Appointments
            .AsNoTracking()
            .Where(x => x.StartDateTime >= start && x.StartDateTime <= end)
            .Select(x => new
            {
                x.ServiceId,
                ServiceName = x.Service.Name,
                x.Status,
                x.Price
            })
            .ToListAsync();

        return appointments
            .GroupBy(x => new { x.ServiceId, x.ServiceName })
            .Select(group => new ServiceReportDto(
                group.Key.ServiceId,
                group.Key.ServiceName,
                group.Count(),
                group.Count(x => x.Status == AppointmentStatus.Completed),
                group.Count(x => x.Status == AppointmentStatus.Cancelled),
                group.Where(x => x.Status == AppointmentStatus.Completed).Sum(x => x.Price)))
            .OrderBy(x => x.ServiceName)
            .ToList();
    }
}
