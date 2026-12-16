using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using VetApp.Entities;
using VetApp.Enums;
using VetApp.Helpers;

namespace VetApp.Data;

public static class DbInitializer
{
    public static async Task SeedAsync(IServiceProvider serviceProvider)
    {
        using var scope = serviceProvider.CreateScope();
        var services = scope.ServiceProvider;

        var db = services.GetRequiredService<ApplicationDbContext>();
        var roleManager = services.GetRequiredService<RoleManager<IdentityRole>>();
        var userManager = services.GetRequiredService<UserManager<ApplicationUser>>();
        var passwordHasher = services.GetRequiredService<IPasswordHasher<ApplicationUser>>();

        await db.Database.MigrateAsync();

        await SeedRolesAsync(roleManager);
        await SeedAdminAsync(userManager, passwordHasher);
        await SeedClinicAsync(db);
        await SeedSpecialtiesAsync(db);
        await SeedSpeciesAsync(db);
        await SeedClinicServicesAsync(db);
        await SeedVeterinariansAsync(db, userManager);
        await SeedMembersPetsAndAppointmentsAsync(db, userManager);
    }

    private static async Task SeedRolesAsync(RoleManager<IdentityRole> roleManager)
    {
        string[] roles = [Roles.Admin, Roles.Veterinarian, Roles.Member];

        foreach (var role in roles)
        {
            if (!await roleManager.RoleExistsAsync(role))
            {
                await roleManager.CreateAsync(new IdentityRole(role));
            }
        }
    }

    private static async Task SeedAdminAsync(
        UserManager<ApplicationUser> userManager,
        IPasswordHasher<ApplicationUser> passwordHasher)
    {
        const string adminEmail = "b241210040@sakarya.edu.tr";
        const string adminPassword = "sau";

        if (await userManager.FindByEmailAsync(adminEmail) is not null)
            return;

        // Normal kullanıcıların şifre politikasını gevşetmeden ödevin zorunlu 'sau' şifresini doğrudan hashleyip ekliyoruz.
        var admin = new ApplicationUser
        {
            UserName = adminEmail,
            Email = adminEmail,
            EmailConfirmed = true,
            FullName = "Klinik Yöneticisi",
            PhoneNumber = "0599 555 00 00",
            IsActive = true,
            CreatedAtUtc = DateTime.UtcNow
        };
        admin.PasswordHash = passwordHasher.HashPassword(admin, adminPassword);

        var result = await userManager.CreateAsync(admin);
        if (result.Succeeded)
        {
            await userManager.AddToRoleAsync(admin, Roles.Admin);
        }
    }

    private static async Task SeedClinicAsync(ApplicationDbContext db)
    {
        if (await db.Clinics.AnyAsync())
            return;

        var clinic = new Clinic
        {
            Name = "İkizler Veteriner Kliniği",
            Description = "Evcil dostlarınız için modern muayene, aşı takibi, cerrahi, egzotik/kanatlı bakımı ve koruyucu hekimlik hizmetleri sunan tam donanımlı veteriner kliniği.",
            Address = "Kemalpaşa Mah. Üniversite Cad. Serdivan / Sakarya",
            Phone = "0599 555 10 20",
            Email = "ikizvet@mail.com",
            WorkingHours =
            [
                new ClinicWorkingHour { DayOfWeek = DayOfWeek.Monday,    OpenTime = new TimeOnly(9, 0),  CloseTime = new TimeOnly(19, 0), IsOpen = true },
                new ClinicWorkingHour { DayOfWeek = DayOfWeek.Tuesday,   OpenTime = new TimeOnly(9, 0),  CloseTime = new TimeOnly(19, 0), IsOpen = true },
                new ClinicWorkingHour { DayOfWeek = DayOfWeek.Wednesday, OpenTime = new TimeOnly(9, 0),  CloseTime = new TimeOnly(19, 0), IsOpen = true },
                new ClinicWorkingHour { DayOfWeek = DayOfWeek.Thursday,  OpenTime = new TimeOnly(9, 0),  CloseTime = new TimeOnly(19, 0), IsOpen = true },
                new ClinicWorkingHour { DayOfWeek = DayOfWeek.Friday,    OpenTime = new TimeOnly(9, 0),  CloseTime = new TimeOnly(19, 0), IsOpen = true },
                new ClinicWorkingHour { DayOfWeek = DayOfWeek.Saturday,  OpenTime = new TimeOnly(10, 0), CloseTime = new TimeOnly(17, 0), IsOpen = true },
                new ClinicWorkingHour { DayOfWeek = DayOfWeek.Sunday,    OpenTime = new TimeOnly(9, 0),  CloseTime = new TimeOnly(17, 0), IsOpen = false }
            ]
        };

        db.Clinics.Add(clinic);
        await db.SaveChangesAsync();
    }

    private static async Task SeedSpecialtiesAsync(ApplicationDbContext db)
    {
        string[] specialtyNames =
        [
            "Küçük Hayvan",
            "Egzotik Hayvan",
            "Kanatlı ve Papağan Hekimliği",
            "Cerrahi",
            "Dermatoloji",
            "Dahiliye",
            "Diş Hekimliği",
            "Ortopedi",
            "Göz Hastalıkları"
        ];

        var existingNames = await db.Specialties.Select(s => s.Name).ToListAsync();
        var missing = specialtyNames
            .Where(name => !existingNames.Contains(name))
            .Select(name => new Specialty { Name = name })
            .ToList();

        if (missing.Count > 0)
        {
            db.Specialties.AddRange(missing);
            await db.SaveChangesAsync();
        }
    }

    private static async Task SeedSpeciesAsync(ApplicationDbContext db)
    {
        string[] speciesNames =
        [
            "Kedi",
            "Köpek",
            "Papağan",
            "Kuş",
            "Tavşan",
            "Kemirgen",
            "Sürüngen",
            "Diğer"
        ];

        var existingNames = await db.Species.Select(s => s.Name).ToListAsync();
        var missing = speciesNames
            .Where(name => !existingNames.Contains(name))
            .Select(name => new Species { Name = name })
            .ToList();

        if (missing.Count > 0)
        {
            db.Species.AddRange(missing);
            await db.SaveChangesAsync();
        }
    }

    private static async Task SeedClinicServicesAsync(ApplicationDbContext db)
    {
        if (!await db.ClinicServices.AnyAsync())
        {
            db.ClinicServices.AddRange(
                new ClinicServiceItem
                {
                    Name = "Genel Muayene",
                    Description = "Kapsamlı fiziksel kontrol, ateş ölçümü ve genel sağlık değerlendirmesi.",
                    DurationMinutes = 30,
                    Price = 600.00m,
                    IsActive = true
                },
                new ClinicServiceItem
                {
                    Name = "Aşı Uygulaması",
                    Description = "Kuduz, karma, lösemi ve parazit koruyucu aşı uygulamaları.",
                    DurationMinutes = 20,
                    Price = 450.00m,
                    IsActive = true
                },
                new ClinicServiceItem
                {
                    Name = "Diş Temizliği",
                    Description = "Ultrasonik diş taşı temizliği ve ağız sağlığı bakımı.",
                    DurationMinutes = 45,
                    Price = 1200.00m,
                    IsActive = true
                },
                new ClinicServiceItem
                {
                    Name = "Kısırlaştırma Operasyonu",
                    Description = "Steril ameliyathane ortamında güvenli kısırlaştırma operasyonu ve ameliyat sonrası takip.",
                    DurationMinutes = 90,
                    Price = 3500.00m,
                    IsActive = true
                },
                new ClinicServiceItem
                {
                    Name = "Dermatolojik Muayene",
                    Description = "Deri, tüy dökülmesi ve alerji kaynaklı rahatsızlıkların tanı ve tedavisi.",
                    DurationMinutes = 30,
                    Price = 750.00m,
                    IsActive = true
                },
                new ClinicServiceItem
                {
                    Name = "Tıraş ve Bakım",
                    Description = "Hijyenik tüy kesimi, tırnak kesimi ve kulak bakımı.",
                    DurationMinutes = 60,
                    Price = 800.00m,
                    IsActive = true
                },
                new ClinicServiceItem
                {
                    Name = "Papağan Sağlık Kontrolü ve Tüy Analizi",
                    Description = "Papağan ve kanatlılar için solunum, kursak, tüy sağlığı ve beslenme kontrolü.",
                    DurationMinutes = 30,
                    Price = 700.00m,
                    IsActive = true
                },
                new ClinicServiceItem
                {
                    Name = "Papağan Gaga ve Tırnak Bakımı",
                    Description = "Papağanlarda aşırı uzayan gaga ve tırnakların stressiz ve güvenli şekilde düzeltilmesi.",
                    DurationMinutes = 20,
                    Price = 400.00m,
                    IsActive = true
                }
            );

            await db.SaveChangesAsync();
        }

        // Mevcut veritabanı migration ile yükseltildiğinde de varsayılan hizmet-tür eşleşmelerini idempotent uygula.
        // Herhangi bir hizmette tür eşleşmesi zaten varsa Admin düzenlemelerini ezmemek için atlanır.
        var hasAnyMapping = await db.ClinicServices.AnyAsync(s => s.TargetSpecies.Any());
        if (hasAnyMapping)
            return;

        var speciesByName = await db.Species.ToDictionaryAsync(s => s.Name);
        var servicesByName = await db.ClinicServices
            .Include(s => s.TargetSpecies)
            .ToDictionaryAsync(s => s.Name);

        // Boş bırakılan hizmetler (Genel Muayene, Aşı Uygulaması, Dermatolojik Muayene) tüm türler için geçerlidir.
        var defaultMappings = new Dictionary<string, string[]>
        {
            ["Diş Temizliği"] = ["Kedi", "Köpek"],
            ["Kısırlaştırma Operasyonu"] = ["Kedi", "Köpek", "Tavşan"],
            ["Tıraş ve Bakım"] = ["Kedi", "Köpek"],
            ["Papağan Sağlık Kontrolü ve Tüy Analizi"] = ["Papağan", "Kuş"],
            ["Papağan Gaga ve Tırnak Bakımı"] = ["Papağan", "Kuş"]
        };

        foreach (var (serviceName, allowedSpeciesNames) in defaultMappings)
        {
            if (!servicesByName.TryGetValue(serviceName, out var service))
                continue;

            foreach (var spName in allowedSpeciesNames)
            {
                if (speciesByName.TryGetValue(spName, out var sp) && service.TargetSpecies.All(x => x.Id != sp.Id))
                {
                    service.TargetSpecies.Add(sp);
                }
            }
        }

        await db.SaveChangesAsync();
    }

    private static async Task SeedVeterinariansAsync(
        ApplicationDbContext db,
        UserManager<ApplicationUser> userManager)
    {
        if (await db.VeterinarianProfiles.AnyAsync())
            return;

        var specialties = await db.Specialties.ToDictionaryAsync(s => s.Name);
        var services = await db.ClinicServices.ToDictionaryAsync(s => s.Name);

        await CreateVeterinarianAsync(
            db, userManager,
            email: "vet.ismail@ikizvet.com",
            password: "Vet123",
            fullName: "Dr. İsmail İkiz",
            phone: "0599 100 10 01",
            bio: "10 yılı aşkın süredir kedi ve köpek dahiliyesi ile koruyucu aşı programları üzerine çalışmaktadır.",
            specialtyList: [specialties["Küçük Hayvan"], specialties["Dahiliye"]],
            serviceList: [services["Genel Muayene"], services["Aşı Uygulaması"], services["Tıraş ve Bakım"]],
            availabilities: BuildWeeklySchedule(
                monToFri: (true, new TimeOnly(9, 0), new TimeOnly(18, 0)),
                saturday: (true, new TimeOnly(10, 0), new TimeOnly(15, 0)),
                sunday: (false, new TimeOnly(9, 0), new TimeOnly(17, 0))));

        await CreateVeterinarianAsync(
            db, userManager,
            email: "vet.gokce@ikizvet.com",
            password: "Vet123",
            fullName: "Dr. Gökçe Aytekin",
            phone: "0599 100 10 02",
            bio: "Yumuşak doku cerrahisi, ortopedi ve veteriner diş hekimliği alanlarında uzmanlaşmıştır.",
            specialtyList: [specialties["Cerrahi"], specialties["Ortopedi"], specialties["Diş Hekimliği"]],
            serviceList: [services["Genel Muayene"], services["Diş Temizliği"], services["Kısırlaştırma Operasyonu"]],
            availabilities: BuildWeeklySchedule(
                monToFri: (true, new TimeOnly(10, 0), new TimeOnly(19, 0)),
                saturday: (false, new TimeOnly(10, 0), new TimeOnly(17, 0)),
                sunday: (false, new TimeOnly(9, 0), new TimeOnly(17, 0))));

        await CreateVeterinarianAsync(
            db, userManager,
            email: "vet.gokhan@ikizvet.com",
            password: "Vet123",
            fullName: "Dr. Gökhan Çelik",
            phone: "0599 100 10 03",
            bio: "Egzotik hayvanlar, papağan hekimliği, veteriner dermatoloji ve göz hastalıkları üzerine hizmet vermektedir.",
            specialtyList:
            [
                specialties["Egzotik Hayvan"],
                specialties["Kanatlı ve Papağan Hekimliği"],
                specialties["Dermatoloji"],
                specialties["Göz Hastalıkları"]
            ],
            serviceList:
            [
                services["Genel Muayene"],
                services["Aşı Uygulaması"],
                services["Dermatolojik Muayene"],
                services["Papağan Sağlık Kontrolü ve Tüy Analizi"],
                services["Papağan Gaga ve Tırnak Bakımı"]
            ],
            availabilities:
            [
                new VeterinarianAvailability { DayOfWeek = DayOfWeek.Monday,    StartTime = new TimeOnly(9, 0),  EndTime = new TimeOnly(17, 0), IsAvailable = false },
                new VeterinarianAvailability { DayOfWeek = DayOfWeek.Tuesday,   StartTime = new TimeOnly(10, 0), EndTime = new TimeOnly(17, 0), IsAvailable = true },
                new VeterinarianAvailability { DayOfWeek = DayOfWeek.Wednesday, StartTime = new TimeOnly(10, 0), EndTime = new TimeOnly(17, 0), IsAvailable = true },
                new VeterinarianAvailability { DayOfWeek = DayOfWeek.Thursday,  StartTime = new TimeOnly(10, 0), EndTime = new TimeOnly(17, 0), IsAvailable = true },
                new VeterinarianAvailability { DayOfWeek = DayOfWeek.Friday,    StartTime = new TimeOnly(10, 0), EndTime = new TimeOnly(17, 0), IsAvailable = true },
                new VeterinarianAvailability { DayOfWeek = DayOfWeek.Saturday,  StartTime = new TimeOnly(10, 0), EndTime = new TimeOnly(17, 0), IsAvailable = true },
                new VeterinarianAvailability { DayOfWeek = DayOfWeek.Sunday,    StartTime = new TimeOnly(9, 0),  EndTime = new TimeOnly(17, 0), IsAvailable = false }
            ]);
    }

    private static async Task CreateVeterinarianAsync(
        ApplicationDbContext db,
        UserManager<ApplicationUser> userManager,
        string email,
        string password,
        string fullName,
        string phone,
        string bio,
        List<Specialty> specialtyList,
        List<ClinicServiceItem> serviceList,
        List<VeterinarianAvailability> availabilities)
    {
        var user = new ApplicationUser
        {
            UserName = email,
            Email = email,
            EmailConfirmed = true,
            FullName = fullName,
            PhoneNumber = phone,
            IsActive = true,
            CreatedAtUtc = DateTime.UtcNow
        };

        var createResult = await userManager.CreateAsync(user, password);
        if (!createResult.Succeeded)
            return;

        await userManager.AddToRoleAsync(user, Roles.Veterinarian);

        var profile = new VeterinarianProfile
        {
            UserId = user.Id,
            Bio = bio,
            Specialties = specialtyList,
            Services = serviceList,
            Availabilities = availabilities
        };

        db.VeterinarianProfiles.Add(profile);
        await db.SaveChangesAsync();
    }

    private static List<VeterinarianAvailability> BuildWeeklySchedule(
        (bool IsAvailable, TimeOnly Start, TimeOnly End) monToFri,
        (bool IsAvailable, TimeOnly Start, TimeOnly End) saturday,
        (bool IsAvailable, TimeOnly Start, TimeOnly End) sunday)
    {
        return
        [
            new VeterinarianAvailability { DayOfWeek = DayOfWeek.Monday,    StartTime = monToFri.Start, EndTime = monToFri.End, IsAvailable = monToFri.IsAvailable },
            new VeterinarianAvailability { DayOfWeek = DayOfWeek.Tuesday,   StartTime = monToFri.Start, EndTime = monToFri.End, IsAvailable = monToFri.IsAvailable },
            new VeterinarianAvailability { DayOfWeek = DayOfWeek.Wednesday, StartTime = monToFri.Start, EndTime = monToFri.End, IsAvailable = monToFri.IsAvailable },
            new VeterinarianAvailability { DayOfWeek = DayOfWeek.Thursday,  StartTime = monToFri.Start, EndTime = monToFri.End, IsAvailable = monToFri.IsAvailable },
            new VeterinarianAvailability { DayOfWeek = DayOfWeek.Friday,    StartTime = monToFri.Start, EndTime = monToFri.End, IsAvailable = monToFri.IsAvailable },
            new VeterinarianAvailability { DayOfWeek = DayOfWeek.Saturday,  StartTime = saturday.Start, EndTime = saturday.End, IsAvailable = saturday.IsAvailable },
            new VeterinarianAvailability { DayOfWeek = DayOfWeek.Sunday,    StartTime = sunday.Start,   EndTime = sunday.End,   IsAvailable = sunday.IsAvailable }
        ];
    }

    private static async Task SeedMembersPetsAndAppointmentsAsync(
        ApplicationDbContext db,
        UserManager<ApplicationUser> userManager)
    {
        if (await db.Pets.AnyAsync())
            return;

        var memberKayra = await CreateMemberAsync(userManager, "uye.kayra@member.com", "Uye123", "Kayra Demir", "0599 200 20 01");
        var memberLevent = await CreateMemberAsync(userManager, "uye.levent@member.com", "Uye123", "Levent Kaldırım", "0599 200 20 02");

        if (memberKayra is null || memberLevent is null)
            return;

        var vetIsmail = await db.VeterinarianProfiles.Include(v => v.User).FirstAsync(v => v.User.Email == "vet.ismail@ikizvet.com");
        var vetGokce = await db.VeterinarianProfiles.Include(v => v.User).FirstAsync(v => v.User.Email == "vet.gokce@ikizvet.com");
        var vetGokhan = await db.VeterinarianProfiles.Include(v => v.User).FirstAsync(v => v.User.Email == "vet.gokhan@ikizvet.com");

        var services = await db.ClinicServices.ToDictionaryAsync(s => s.Name);
        var speciesMap = await db.Species.ToDictionaryAsync(s => s.Name);
        var today = ClinicTimeHelper.Today;

        var bonbon = new Pet
        {
            OwnerId = memberKayra.Id,
            Name = "Bonbon",
            SpeciesId = speciesMap["Kedi"].Id,
            Breed = "British Shorthair",
            BirthDate = today.AddYears(-2).AddMonths(-3),
            WeightKg = 4.20m,
            IsActive = true
        };

        var boz = new Pet
        {
            OwnerId = memberKayra.Id,
            Name = "Boz",
            SpeciesId = speciesMap["Köpek"].Id,
            Breed = "Golden Retriever",
            BirthDate = today.AddYears(-3).AddMonths(-6),
            WeightKg = 28.50m,
            IsActive = true
        };

        var pasa = new Pet
        {
            OwnerId = memberLevent.Id,
            Name = "Paşa",
            SpeciesId = speciesMap["Papağan"].Id,
            Breed = "Afrika Gri (Jako) Papağanı",
            BirthDate = today.AddYears(-4),
            WeightKg = 0.45m,
            IsActive = true
        };

        var mango = new Pet
        {
            OwnerId = memberLevent.Id,
            Name = "Mango",
            SpeciesId = speciesMap["Papağan"].Id,
            Breed = "Conure Papağanı",
            BirthDate = today.AddYears(-2),
            WeightKg = 0.10m,
            IsActive = true
        };

        db.Pets.AddRange(bonbon, boz, pasa, mango);
        await db.SaveChangesAsync();

        // Aşı kayıtları (Yalnızca Veteriner tarafından girilmiş örnek veriler)
        db.VaccinationRecords.AddRange(
            new VaccinationRecord
            {
                PetId = bonbon.Id,
                VaccineName = "Kuduz Aşısı",
                AdministeredDate = today.AddMonths(-6),
                NextDueDate = today.AddMonths(6),
                Notes = "Yan etki gözlenmedi.",
                RecordedByUserId = vetIsmail.UserId,
                CreatedAtUtc = DateTime.UtcNow
            },
            new VaccinationRecord
            {
                PetId = bonbon.Id,
                VaccineName = "Karma Aşı (FVRCP)",
                AdministeredDate = today.AddMonths(-11).AddDays(-15),
                NextDueDate = today.AddDays(15),
                Notes = "Yıllık tekrar dozu yaklaşıyor.",
                RecordedByUserId = vetIsmail.UserId,
                CreatedAtUtc = DateTime.UtcNow
            },
            new VaccinationRecord
            {
                PetId = boz.Id,
                VaccineName = "İç-Dış Parazit Uygulaması",
                AdministeredDate = today.AddMonths(-2),
                NextDueDate = today.AddMonths(1),
                Notes = "3 aylık periyodik koruma.",
                RecordedByUserId = vetIsmail.UserId,
                CreatedAtUtc = DateTime.UtcNow
            },
            new VaccinationRecord
            {
                PetId = boz.Id,
                VaccineName = "Karma Aşı (DHPPi)",
                AdministeredDate = today.AddMonths(-12).AddDays(-10),
                NextDueDate = today.AddDays(-10),
                Notes = "Yıllık tekrar dozu zamanı geçti; en kısa sürede yenilenmesi önerilir.",
                RecordedByUserId = vetIsmail.UserId,
                CreatedAtUtc = DateTime.UtcNow
            },
            new VaccinationRecord
            {
                PetId = pasa.Id,
                VaccineName = "Avian Polyomavirus Aşısı",
                AdministeredDate = today.AddMonths(-10),
                NextDueDate = today.AddMonths(2),
                Notes = "Papağan koruyucu aşı programı kapsamında uygulandı.",
                RecordedByUserId = vetGokhan.UserId,
                CreatedAtUtc = DateTime.UtcNow
            },
            new VaccinationRecord
            {
                PetId = mango.Id,
                VaccineName = "Dış Parazit ve Akar Koruma Uygulaması",
                AdministeredDate = today.AddMonths(-5),
                NextDueDate = today.AddMonths(1),
                Notes = "Tüy ve deri sağlığı için rutin koruma.",
                RecordedByUserId = vetGokhan.UserId,
                CreatedAtUtc = DateTime.UtcNow
            }
        );

        // Örnek randevular (Tüm 6 yaşam döngüsü durumunu ve sonuç bekleyen senaryoları kapsar)
        var muayene = services["Genel Muayene"];
        var disTemizligi = services["Diş Temizliği"];
        var asi = services["Aşı Uygulaması"];
        var kisirlastirma = services["Kısırlaştırma Operasyonu"];
        var dermatoloji = services["Dermatolojik Muayene"];
        var tirasBakim = services["Tıraş ve Bakım"];
        var papaganKontrol = services["Papağan Sağlık Kontrolü ve Tüy Analizi"];
        var papaganGagaBakim = services["Papağan Gaga ve Tırnak Bakımı"];

        DayOfWeek[] weekdays = [DayOfWeek.Monday, DayOfWeek.Tuesday, DayOfWeek.Wednesday, DayOfWeek.Thursday, DayOfWeek.Friday];
        DayOfWeek[] gokhanDays = [DayOfWeek.Tuesday, DayOfWeek.Wednesday, DayOfWeek.Thursday, DayOfWeek.Friday, DayOfWeek.Saturday];

        var nextIsmailDay = FindNextMatchingDay(today.AddDays(9), weekdays);
        var nextGokhanDay = FindNextMatchingDay(today.AddDays(10), gokhanDays);
        var nextIsmailPendingDay = FindNextMatchingDay(today.AddDays(12), weekdays);

        var prevIsmailAwaitingDay = FindPreviousMatchingDay(today.AddDays(-1), weekdays);
        var prevGokhanAwaitingDay = FindPreviousMatchingDay(today.AddDays(-1), gokhanDays);

        var completedIsmailDay = FindPreviousMatchingDay(today.AddDays(-10), weekdays);
        var completedGokceDay = FindPreviousMatchingDay(today.AddDays(-5), weekdays);
        var completedGokhanDay = FindPreviousMatchingDay(today.AddDays(-3), gokhanDays);

        var noShowGokceDay = FindPreviousMatchingDay(today.AddDays(-7), weekdays);
        var rejectedGokceDay = FindPreviousMatchingDay(today.AddDays(-6), weekdays);
        var cancelledGokhanDay = FindPreviousMatchingDay(today.AddDays(-4), gokhanDays);

        db.Appointments.AddRange(
            // --- 3 Tamamlanmış (Net Ciro başlangıcı: 2.200 ₺) ---
            new Appointment
            {
                PetId = bonbon.Id,
                OwnerId = memberKayra.Id,
                VeterinarianProfileId = vetIsmail.Id,
                ServiceId = muayene.Id,
                AppointmentDate = completedIsmailDay,
                StartTime = new TimeOnly(10, 0),
                EndTime = new TimeOnly(10, 0).AddMinutes(muayene.DurationMinutes),
                DurationMinutesAtBooking = muayene.DurationMinutes,
                PriceAtBooking = muayene.Price,
                Status = AppointmentStatus.Completed,
                OwnerNotes = "Yıllık genel kontrol.",
                ExaminationNotes = "Genel sağlık durumu çok iyi, kilo ideal aralıkta. Yaklaşan karma aşı takibi önerildi.",
                CreatedAtUtc = DateTime.UtcNow.AddDays(-12),
                UpdatedAtUtc = DateTime.UtcNow.AddDays(-10)
            },
            new Appointment
            {
                PetId = boz.Id,
                OwnerId = memberKayra.Id,
                VeterinarianProfileId = vetGokce.Id,
                ServiceId = disTemizligi.Id,
                AppointmentDate = completedGokceDay,
                StartTime = new TimeOnly(14, 0),
                EndTime = new TimeOnly(14, 0).AddMinutes(disTemizligi.DurationMinutes),
                DurationMinutesAtBooking = disTemizligi.DurationMinutes,
                PriceAtBooking = disTemizligi.Price,
                Status = AppointmentStatus.Completed,
                OwnerNotes = "Ağız kokusu şikayeti.",
                ExaminationNotes = "Ultrasonik diş taşı temizliği başarıyla tamamlandı. 6 ay sonra kontrol önerilir.",
                CreatedAtUtc = DateTime.UtcNow.AddDays(-7),
                UpdatedAtUtc = DateTime.UtcNow.AddDays(-5)
            },
            new Appointment
            {
                PetId = pasa.Id,
                OwnerId = memberLevent.Id,
                VeterinarianProfileId = vetGokhan.Id,
                ServiceId = papaganGagaBakim.Id,
                AppointmentDate = completedGokhanDay,
                StartTime = new TimeOnly(11, 0),
                EndTime = new TimeOnly(11, 0).AddMinutes(papaganGagaBakim.DurationMinutes),
                DurationMinutesAtBooking = papaganGagaBakim.DurationMinutes,
                PriceAtBooking = papaganGagaBakim.Price,
                Status = AppointmentStatus.Completed,
                OwnerNotes = "Gaga ucu ve tırnaklar uzamıştı.",
                ExaminationNotes = "Gaga ucu ve tırnaklar stressiz şekilde kısaltıldı, mineral blok kullanımı önerildi.",
                CreatedAtUtc = DateTime.UtcNow.AddDays(-5),
                UpdatedAtUtc = DateTime.UtcNow.AddDays(-3)
            },
            // --- 2 Saati Geçmiş Onaylı (Sonuçlandırılmayı Bekliyor — Canlı Tamamla & No-Show demosu için) ---
            new Appointment
            {
                PetId = boz.Id,
                OwnerId = memberKayra.Id,
                VeterinarianProfileId = vetIsmail.Id,
                ServiceId = tirasBakim.Id,
                AppointmentDate = prevIsmailAwaitingDay,
                StartTime = new TimeOnly(14, 0),
                EndTime = new TimeOnly(14, 0).AddMinutes(tirasBakim.DurationMinutes),
                DurationMinutesAtBooking = tirasBakim.DurationMinutes,
                PriceAtBooking = tirasBakim.Price,
                Status = AppointmentStatus.Approved,
                OwnerNotes = "Mevsim geçişi tüy bakımı ve tırnak kesimi.",
                CreatedAtUtc = DateTime.UtcNow.AddDays(-4),
                UpdatedAtUtc = DateTime.UtcNow.AddDays(-3)
            },
            new Appointment
            {
                PetId = pasa.Id,
                OwnerId = memberLevent.Id,
                VeterinarianProfileId = vetGokhan.Id,
                ServiceId = dermatoloji.Id,
                AppointmentDate = prevGokhanAwaitingDay,
                StartTime = new TimeOnly(15, 0),
                EndTime = new TimeOnly(15, 0).AddMinutes(dermatoloji.DurationMinutes),
                DurationMinutesAtBooking = dermatoloji.DurationMinutes,
                PriceAtBooking = dermatoloji.Price,
                Status = AppointmentStatus.Approved,
                OwnerNotes = "Kanat altında hafif tüy seyrelmesi gözlemlendi.",
                CreatedAtUtc = DateTime.UtcNow.AddDays(-3),
                UpdatedAtUtc = DateTime.UtcNow.AddDays(-2)
            },
            // --- 1 Gelecek Onaylı ---
            new Appointment
            {
                PetId = bonbon.Id,
                OwnerId = memberKayra.Id,
                VeterinarianProfileId = vetIsmail.Id,
                ServiceId = asi.Id,
                AppointmentDate = nextIsmailDay,
                StartTime = new TimeOnly(11, 0),
                EndTime = new TimeOnly(11, 0).AddMinutes(asi.DurationMinutes),
                DurationMinutesAtBooking = asi.DurationMinutes,
                PriceAtBooking = asi.Price,
                Status = AppointmentStatus.Approved,
                OwnerNotes = "Yaklaşan karma aşı dozu için randevu.",
                CreatedAtUtc = DateTime.UtcNow.AddDays(-1),
                UpdatedAtUtc = DateTime.UtcNow
            },
            // --- 2 Gelecek Onay Bekleyen ---
            new Appointment
            {
                PetId = mango.Id,
                OwnerId = memberLevent.Id,
                VeterinarianProfileId = vetGokhan.Id,
                ServiceId = papaganKontrol.Id,
                AppointmentDate = nextGokhanDay,
                StartTime = new TimeOnly(13, 0),
                EndTime = new TimeOnly(13, 0).AddMinutes(papaganKontrol.DurationMinutes),
                DurationMinutesAtBooking = papaganKontrol.DurationMinutes,
                PriceAtBooking = papaganKontrol.Price,
                Status = AppointmentStatus.Pending,
                OwnerNotes = "Tüy dökümü döneminde genel kontrol ve vitamin değerlendirmesi.",
                CreatedAtUtc = DateTime.UtcNow
            },
            new Appointment
            {
                PetId = boz.Id,
                OwnerId = memberKayra.Id,
                VeterinarianProfileId = vetIsmail.Id,
                ServiceId = muayene.Id,
                AppointmentDate = nextIsmailPendingDay,
                StartTime = new TimeOnly(15, 0),
                EndTime = new TimeOnly(15, 0).AddMinutes(muayene.DurationMinutes),
                DurationMinutesAtBooking = muayene.DurationMinutes,
                PriceAtBooking = muayene.Price,
                Status = AppointmentStatus.Pending,
                OwnerNotes = "Gecikmiş karma aşısı öncesinde genel sağlık kontrolü talebi.",
                CreatedAtUtc = DateTime.UtcNow
            },
            // --- Geçmiş Sonuçlar: NoShow, Rejected, Cancelled (Net Ciro'ya dahil değil) ---
            new Appointment
            {
                PetId = bonbon.Id,
                OwnerId = memberKayra.Id,
                VeterinarianProfileId = vetGokce.Id,
                ServiceId = disTemizligi.Id,
                AppointmentDate = noShowGokceDay,
                StartTime = new TimeOnly(11, 0),
                EndTime = new TimeOnly(11, 0).AddMinutes(disTemizligi.DurationMinutes),
                DurationMinutesAtBooking = disTemizligi.DurationMinutes,
                PriceAtBooking = disTemizligi.Price,
                Status = AppointmentStatus.NoShow,
                OwnerNotes = "Diş taşı kontrolü.",
                StatusReason = "Hasta randevu saatinde katılım sağlamadı.",
                CreatedAtUtc = DateTime.UtcNow.AddDays(-9),
                UpdatedAtUtc = DateTime.UtcNow.AddDays(-7)
            },
            new Appointment
            {
                PetId = boz.Id,
                OwnerId = memberKayra.Id,
                VeterinarianProfileId = vetGokce.Id,
                ServiceId = kisirlastirma.Id,
                AppointmentDate = rejectedGokceDay,
                StartTime = new TimeOnly(15, 0),
                EndTime = new TimeOnly(15, 0).AddMinutes(kisirlastirma.DurationMinutes),
                DurationMinutesAtBooking = kisirlastirma.DurationMinutes,
                PriceAtBooking = kisirlastirma.Price,
                Status = AppointmentStatus.Rejected,
                OwnerNotes = "Kısırlaştırma operasyonu talebi.",
                StatusReason = "Operasyon öncesi kan tahlili ve genel muayene randevusu önerildi.",
                CreatedAtUtc = DateTime.UtcNow.AddDays(-8),
                UpdatedAtUtc = DateTime.UtcNow.AddDays(-7)
            },
            new Appointment
            {
                PetId = mango.Id,
                OwnerId = memberLevent.Id,
                VeterinarianProfileId = vetGokhan.Id,
                ServiceId = papaganGagaBakim.Id,
                AppointmentDate = cancelledGokhanDay,
                StartTime = new TimeOnly(14, 0),
                EndTime = new TimeOnly(14, 0).AddMinutes(papaganGagaBakim.DurationMinutes),
                DurationMinutesAtBooking = papaganGagaBakim.DurationMinutes,
                PriceAtBooking = papaganGagaBakim.Price,
                Status = AppointmentStatus.Cancelled,
                OwnerNotes = "Rutin gaga bakımı.",
                StatusReason = "Randevu hayvan sahibi tarafından iptal edildi.",
                CreatedAtUtc = DateTime.UtcNow.AddDays(-6),
                UpdatedAtUtc = DateTime.UtcNow.AddDays(-5)
            }
        );

        await db.SaveChangesAsync();
    }

    private static async Task<ApplicationUser?> CreateMemberAsync(
        UserManager<ApplicationUser> userManager,
        string email,
        string password,
        string fullName,
        string phone)
    {
        var existing = await userManager.FindByEmailAsync(email);
        if (existing is not null)
            return existing;

        var member = new ApplicationUser
        {
            UserName = email,
            Email = email,
            EmailConfirmed = true,
            FullName = fullName,
            PhoneNumber = phone,
            IsActive = true,
            CreatedAtUtc = DateTime.UtcNow
        };

        var result = await userManager.CreateAsync(member, password);
        if (!result.Succeeded)
            return null;

        await userManager.AddToRoleAsync(member, Roles.Member);
        return member;
    }

    private static DateOnly FindNextMatchingDay(DateOnly startDate, DayOfWeek[] allowedDays)
    {
        var current = startDate;
        while (!allowedDays.Contains(current.DayOfWeek))
        {
            current = current.AddDays(1);
        }

        return current;
    }

    private static DateOnly FindPreviousMatchingDay(DateOnly startDate, DayOfWeek[] allowedDays)
    {
        var current = startDate;
        while (!allowedDays.Contains(current.DayOfWeek))
        {
            current = current.AddDays(-1);
        }

        return current;
    }
}
