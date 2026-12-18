using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using VetCare.Data;
using VetCare.Models.Entities;

namespace VetCare.Services;

public class DatabaseSeeder(
    ApplicationDbContext dbContext,
    UserManager<ApplicationUser> userManager,
    RoleManager<IdentityRole> roleManager,
    IConfiguration configuration,
    ILogger<DatabaseSeeder> logger)
{
    private static readonly string[] Roles = ["Admin", "Veterinarian", "Member"];

    public async Task SeedAsync()
    {
        foreach (var role in Roles)
        {
            if (!await roleManager.RoleExistsAsync(role))
            {
                var result = await roleManager.CreateAsync(new IdentityRole(role));
                EnsureSucceeded(result, $"Rol oluşturulamadı: {role}");
            }
        }

        var adminEmail = configuration["Seed:Admin:Email"];
        var adminPassword = configuration["Seed:Admin:Password"];
        if (!string.IsNullOrWhiteSpace(adminEmail) && !string.IsNullOrWhiteSpace(adminPassword))
        {
            await EnsureUserAsync(adminEmail, adminPassword, "Sistem", "Yöneticisi", "Admin", allowShortPassword: true);
        }
        else
        {
            logger.LogWarning("Admin hesabı oluşturulmadı. Seed:Admin:Email ve Seed:Admin:Password ayarlayın.");
        }

        var demoPassword = configuration["Seed:DemoPassword"];
        ApplicationUser? firstOwner = null;
        ApplicationUser? secondOwner = null;
        ApplicationUser? firstVetUser = null;
        ApplicationUser? secondVetUser = null;
        if (!string.IsNullOrWhiteSpace(demoPassword))
        {
            firstOwner = await EnsureUserAsync("ayse.ornek@sakarya.edu.tr", demoPassword, "Ayşe", "Örnek", "Member");
            secondOwner = await EnsureUserAsync("mehmet.ornek@sakarya.edu.tr", demoPassword, "Mehmet", "Örnek", "Member");
            firstVetUser = await EnsureUserAsync("dr.elif@sakarya.edu.tr", demoPassword, "Elif", "Yılmaz", "Veterinarian");
            secondVetUser = await EnsureUserAsync("dr.mert@sakarya.edu.tr", demoPassword, "Mert", "Kaya", "Veterinarian");
        }
        else
        {
            logger.LogWarning("Demo hesapları oluşturulmadı. Seed:DemoPassword ayarlayın.");
        }

        var clinic = await dbContext.Clinics.SingleOrDefaultAsync(x => x.Name == "VetCare Sakarya Veteriner Kliniği");
        if (clinic is null)
        {
            clinic = new Clinic
            {
                Name = "VetCare Sakarya Veteriner Kliniği",
                Address = "Serdivan, Sakarya",
                Phone = "0264 000 00 00",
                Description = "Evcil dostlarınız için genel muayene ve bakım hizmetleri."
            };
            dbContext.Clinics.Add(clinic);
            await dbContext.SaveChangesAsync();
        }

        if (!await dbContext.ClinicWorkingHours.AnyAsync(x => x.ClinicId == clinic.Id))
        {
            for (var day = DayOfWeek.Monday; day <= DayOfWeek.Saturday; day++)
            {
                dbContext.ClinicWorkingHours.Add(new ClinicWorkingHour
                {
                    ClinicId = clinic.Id,
                    DayOfWeek = day,
                    StartTime = new TimeOnly(9, 0),
                    EndTime = new TimeOnly(18, 0)
                });
            }

            dbContext.ClinicWorkingHours.Add(new ClinicWorkingHour
            {
                ClinicId = clinic.Id,
                DayOfWeek = DayOfWeek.Sunday,
                IsClosed = true
            });
        }

        var serviceDetails = new[]
        {
            ("Genel muayene", "Rutin sağlık kontrolü.", 30, 500m),
            ("Aşı uygulaması", "Temel aşı uygulaması.", 20, 350m),
            ("Kısırlaştırma", "Kısırlaştırma öncesi değerlendirme ve operasyon.", 90, 2500m),
            ("Diş temizliği", "Ağız ve diş sağlığı bakımı.", 45, 900m),
            ("Tıraş ve bakım", "Tüy bakımı ve tıraş hizmeti.", 60, 700m)
        };
        foreach (var (name, description, duration, price) in serviceDetails)
        {
            if (!await dbContext.Services.AnyAsync(x => x.ClinicId == clinic.Id && x.Name == name))
            {
                dbContext.Services.Add(new VetCare.Models.Entities.Service
                {
                    ClinicId = clinic.Id,
                    Name = name,
                    Description = description,
                    DurationMinutes = duration,
                    Price = price,
                    IsActive = true
                });
            }
        }

        var specialtyNames = new[] { "Küçük hayvan hekimliği", "Cerrahi", "Diş sağlığı" };
        foreach (var name in specialtyNames)
        {
            if (!await dbContext.Specialties.AnyAsync(x => x.Name == name))
            {
                dbContext.Specialties.Add(new Specialty { Name = name });
            }
        }

        await dbContext.SaveChangesAsync();

        if (firstVetUser is not null && secondVetUser is not null)
        {
            await using var demoTransaction = await dbContext.Database.BeginTransactionAsync();
            var newDemoSchedule = !await dbContext.Veterinarians.AnyAsync(x => x.UserId == firstVetUser.Id);
            var services = await dbContext.Services.OrderBy(x => x.Id).ToListAsync();
            var specialties = await dbContext.Specialties.OrderBy(x => x.Id).ToListAsync();
            var firstVet = await EnsureVeterinarianAsync(firstVetUser, clinic, "Genel muayene ve koruyucu hekimlik.");
            var secondVet = await EnsureVeterinarianAsync(secondVetUser, clinic, "Cerrahi ve diş sağlığı.");

            await EnsureVetLinksAsync(firstVet, services.Take(3), specialties.Take(2));
            await EnsureVetLinksAsync(secondVet, services.Skip(2), specialties.Skip(1));


            if (firstOwner is not null && secondOwner is not null)
            {
                var pets = await EnsurePetsAsync(firstOwner, secondOwner);
                var firstVaccineExists = await dbContext.VaccinationRecords.AnyAsync(x => x.PetId == pets[0].Id);
                if (!firstVaccineExists)
                {
                    dbContext.VaccinationRecords.Add(new VaccinationRecord
                    {
                        PetId = pets[0].Id,
                        VeterinarianId = firstVet.Id,
                        VaccineName = "Karma aşı",
                        VaccinationDate = DateOnly.FromDateTime(DateTime.Today.AddMonths(-2)),
                        NextDoseDate = DateOnly.FromDateTime(DateTime.Today.AddMonths(10)),
                        Notes = "Örnek aşı kaydı"
                    });
                }

                var secondVaccineExists = await dbContext.VaccinationRecords.AnyAsync(x => x.PetId == pets[2].Id);
                if (!secondVaccineExists)
                {
                    dbContext.VaccinationRecords.Add(new VaccinationRecord
                    {
                        PetId = pets[2].Id,
                        VeterinarianId = secondVet.Id,
                        VaccineName = "Kuduz aşısı",
                        VaccinationDate = DateOnly.FromDateTime(DateTime.Today.AddMonths(-1)),
                        NextDoseDate = DateOnly.FromDateTime(DateTime.Today.AddMonths(11)),
                        Notes = "Örnek aşı kaydı"
                    });
                }

                if (newDemoSchedule)
                    await EnsureDemoAppointmentsAsync(pets, firstVet, secondVet, services);
            }
            await dbContext.SaveChangesAsync();
            await demoTransaction.CommitAsync();
        }

        await dbContext.SaveChangesAsync();
    }

    private async Task<ApplicationUser> EnsureUserAsync(
        string email, string password, string firstName, string lastName, string role, bool allowShortPassword = false)
    {
        var user = await userManager.FindByEmailAsync(email);
        if (user is null)
        {
            user = new ApplicationUser
            {
                UserName = email,
                Email = email,
                EmailConfirmed = true,
                FirstName = firstName,
                LastName = lastName
            };
            IdentityResult createResult;
            if (allowShortPassword)
            {
                user.PasswordHash = userManager.PasswordHasher.HashPassword(user, password);
                createResult = await userManager.CreateAsync(user);
            }
            else
            {
                createResult = await userManager.CreateAsync(user, password);
            }

            EnsureSucceeded(createResult, $"Kullanıcı oluşturulamadı: {email}");
        }

        if (!await userManager.IsInRoleAsync(user, role))
        {
            var roleResult = await userManager.AddToRoleAsync(user, role);
            EnsureSucceeded(roleResult, $"Kullanıcıya rol atanamadı: {email}");
        }

        return user;
    }

    private async Task<Veterinarian> EnsureVeterinarianAsync(ApplicationUser user, Clinic clinic, string biography)
    {
        var veterinarian = await dbContext.Veterinarians.SingleOrDefaultAsync(x => x.UserId == user.Id);
        if (veterinarian is not null)
        {
            return veterinarian;
        }

        veterinarian = new Veterinarian
        {
            UserId = user.Id,
            ClinicId = clinic.Id,
            Biography = biography,
            IsActive = true
        };
        dbContext.Veterinarians.Add(veterinarian);
        await dbContext.SaveChangesAsync();
        await EnsureAvailabilityAsync(veterinarian);
        return veterinarian;
    }

    private async Task EnsureVetLinksAsync(
        Veterinarian veterinarian,
        IEnumerable<VetCare.Models.Entities.Service> services,
        IEnumerable<Specialty> specialties)
    {
        foreach (var service in services)
        {
            if (!await dbContext.VeterinarianServices.AnyAsync(x =>
                    x.VeterinarianId == veterinarian.Id && x.ServiceId == service.Id))
            {
                dbContext.VeterinarianServices.Add(new VeterinarianService
                {
                    VeterinarianId = veterinarian.Id,
                    ServiceId = service.Id
                });
            }
        }

        foreach (var specialty in specialties)
        {
            if (!await dbContext.VeterinarianSpecialties.AnyAsync(x =>
                    x.VeterinarianId == veterinarian.Id && x.SpecialtyId == specialty.Id))
            {
                dbContext.VeterinarianSpecialties.Add(new VeterinarianSpecialty
                {
                    VeterinarianId = veterinarian.Id,
                    SpecialtyId = specialty.Id
                });
            }
        }

        await dbContext.SaveChangesAsync();
    }

    private async Task EnsureAvailabilityAsync(Veterinarian veterinarian)
    {
        if (await dbContext.VeterinarianAvailabilities.AnyAsync(x => x.VeterinarianId == veterinarian.Id))
        {
            return;
        }

        foreach (var day in new[] { DayOfWeek.Monday, DayOfWeek.Tuesday, DayOfWeek.Wednesday, DayOfWeek.Thursday, DayOfWeek.Friday })
        {
            dbContext.VeterinarianAvailabilities.Add(new VeterinarianAvailability
            {
                VeterinarianId = veterinarian.Id,
                DayOfWeek = day,
                StartTime = new TimeOnly(9, 0),
                EndTime = new TimeOnly(17, 0)
            });
        }

        dbContext.VeterinarianAvailabilities.Add(new VeterinarianAvailability
        {
            VeterinarianId = veterinarian.Id,
            DayOfWeek = DayOfWeek.Monday,
            StartTime = new TimeOnly(18, 0),
            EndTime = new TimeOnly(20, 0)
        });
        await dbContext.SaveChangesAsync();
    }

    private async Task<List<Pet>> EnsurePetsAsync(ApplicationUser firstOwner, ApplicationUser secondOwner)
    {
        var pets = new List<Pet>();
        var examples = new[]
        {
            (firstOwner.Id, "Tarçın", "Kedi", "Tekir", 4.2m),
            (firstOwner.Id, "Pamuk", "Köpek", "Golden Retriever", 18m),
            (secondOwner.Id, "Maviş", "Kuş", "Muhabbet kuşu", 0.1m)
        };

        foreach (var example in examples)
        {
            var pet = await dbContext.Pets.SingleOrDefaultAsync(x =>
                x.OwnerId == example.Id && x.Name == example.Item2);
            if (pet is null)
            {
                pet = new Pet
                {
                    OwnerId = example.Id,
                    Name = example.Item2,
                    Species = example.Item3,
                    Breed = example.Item4,
                    BirthDate = DateOnly.FromDateTime(DateTime.Today.AddYears(-2)),
                    WeightKg = example.Item5
                };
                dbContext.Pets.Add(pet);
                await dbContext.SaveChangesAsync();
            }

            pets.Add(pet);
        }

        return pets;
    }

    private async Task EnsureDemoAppointmentsAsync(
        IReadOnlyList<Pet> pets,
        Veterinarian firstVet,
        Veterinarian secondVet,
        IReadOnlyList<Models.Entities.Service> services)
    {
        var general = services.Single(x => x.Name == "Genel muayene");
        var vaccine = services.Single(x => x.Name == "Aşı uygulaması");
        var dental = services.Single(x => x.Name == "Diş temizliği");

        var examples = new[]
        {
            new { Pet = pets[0], Vet = firstVet, Service = general, Start = DateTime.Today.AddDays(2).AddHours(10), Status = Models.Enums.AppointmentStatus.Pending, Notes = "[Demo] Bekleyen randevu" },
            new { Pet = pets[1], Vet = secondVet, Service = dental, Start = DateTime.Today.AddDays(5).AddHours(11), Status = Models.Enums.AppointmentStatus.Approved, Notes = "[Demo] Onaylanmış randevu" },
            new { Pet = pets[2], Vet = secondVet, Service = vaccine, Start = DateTime.Today.AddDays(7).AddHours(14), Status = Models.Enums.AppointmentStatus.Rejected, Notes = "[Demo] Reddedilmiş randevu" },
            new { Pet = pets[0], Vet = firstVet, Service = vaccine, Start = DateTime.Today.AddDays(-7).AddHours(9), Status = Models.Enums.AppointmentStatus.Completed, Notes = "[Demo] Tamamlanmış randevu" },
            new { Pet = pets[1], Vet = firstVet, Service = general, Start = DateTime.Today.AddDays(-3).AddHours(15), Status = Models.Enums.AppointmentStatus.Cancelled, Notes = "[Demo] İptal edilmiş randevu" }
        };

        foreach (var example in examples)
        {
            if (await dbContext.Appointments.AnyAsync(x => x.OwnerNotes == example.Notes))
            {
                continue;
            }

            var appointment = new Appointment
            {
                PetId = example.Pet.Id,
                VeterinarianId = example.Vet.Id,
                ServiceId = example.Service.Id,
                StartDateTime = example.Start,
                EndDateTime = example.Start.AddMinutes(example.Service.DurationMinutes),
                DurationMinutes = example.Service.DurationMinutes,
                Price = example.Service.Price,
                Status = example.Status,
                OwnerNotes = example.Notes,
                RejectionReason = example.Status == Models.Enums.AppointmentStatus.Rejected
                    ? "Demo kayıt: uygun alternatif ile yeniden randevu oluşturulabilir."
                    : string.Empty,
                CreatedAt = DateTime.UtcNow
            };
            dbContext.Appointments.Add(appointment);
            await dbContext.SaveChangesAsync();

            if (example.Status == Models.Enums.AppointmentStatus.Completed)
            {
                dbContext.ExaminationNotes.Add(new ExaminationNote
                {
                    AppointmentId = appointment.Id,
                    Symptoms = "Rutin kontrol sırasında belirgin rahatsızlık belirtilmedi.",
                    Diagnosis = "Genel sağlık durumu iyi.",
                    Treatment = "Mevcut bakım planına devam edildi.",
                    Recommendations = "Düzenli beslenme, 12 ay sonra kontrol.",
                    CreatedAt = DateTime.UtcNow
                });
                await dbContext.SaveChangesAsync();
            }
        }
    }

    private static void EnsureSucceeded(IdentityResult result, string message)
    {
        if (!result.Succeeded)
        {
            throw new InvalidOperationException($"{message} {string.Join("; ", result.Errors.Select(x => x.Description))}");
        }
    }
}
