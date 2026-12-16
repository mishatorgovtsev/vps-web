using VPS.Web.Models;
using VPS.Web.Services;

namespace VPS.Web.Data;

public static class DbSeeder
{
    private const string ManagerPosition = "Менеджер";
    private const string ForemanPosition = "Прораб";

    public static void Seed(AppDbContext db)
    {
        SeedWorkTypesAndTemplates(db);
        SeedWorkers(db);
        SeedUsers(db);
        SeedDemoRequests(db);
    }

    private static void SeedWorkTypesAndTemplates(AppDbContext db)
    {
        if (db.WorkTypes.Any()) return;

        var gas = new WorkType { Name = "Газификация" };
        var water = new WorkType { Name = "Водоснабжение" };
        var sewer = new WorkType { Name = "Водоотведение" };
        var heat = new WorkType { Name = "Теплоснабжение" };
        db.WorkTypes.AddRange(gas, water, sewer, heat);
        db.SaveChanges();

        db.StageTemplates.AddRange(
            Template(gas,
                ("Проектирование", 10),
                ("Согласование", 14),
                ("Монтаж газопровода", 20),
                ("Пусконаладка и сдача", 7)));

        db.StageTemplates.AddRange(
            Template(water,
                ("Проектирование", 7),
                ("Согласование", 10),
                ("Монтаж водопровода", 15),
                ("Испытания и сдача", 5)));

        db.StageTemplates.AddRange(
            Template(sewer,
                ("Проектирование", 8),
                ("Согласование", 10),
                ("Монтаж канализации", 18),
                ("Испытания и сдача", 5)));

        db.StageTemplates.AddRange(
            Template(heat,
                ("Проектирование", 12),
                ("Согласование", 14),
                ("Монтаж теплотрассы", 25),
                ("Пуск и сдача", 7)));

        db.SaveChanges();
    }

    private static IEnumerable<StageTemplate> Template(
        WorkType workType, params (string Name, int Days)[] stages) =>
        stages.Select((s, i) => new StageTemplate
        {
            WorkType = workType,
            OrderNumber = i + 1,
            Name = s.Name,
            DurationDays = s.Days
        });

    private static void SeedWorkers(AppDbContext db)
    {
        if (db.Workers.Any()) return;

        db.Workers.AddRange(
            new Worker { FullName = "Орлова Светлана Викторовна", Position = ManagerPosition, Phone = "+7 (900) 555-01-01" },
            new Worker { FullName = "Громов Денис Павлович", Position = ManagerPosition, Phone = "+7 (900) 555-01-02" },
            new Worker { FullName = "Ветров Артём Игоревич", Position = ForemanPosition, Phone = "+7 (900) 555-01-03" },
            new Worker { FullName = "Лесникова Марина Олеговна", Position = ForemanPosition, Phone = "+7 (900) 555-01-04" },
            new Worker { FullName = "Зимин Павел Андреевич", Position = ForemanPosition, Phone = "+7 (900) 555-01-05" });

        db.SaveChanges();
    }

    private static void SeedUsers(AppDbContext db)
    {
        if (db.Users.Any()) return;

        var managers = db.Workers
            .Where(w => w.Position == ManagerPosition)
            .OrderBy(w => w.WorkerId)
            .ToList();

        var foremen = db.Workers
            .Where(w => w.Position == ForemanPosition)
            .OrderBy(w => w.WorkerId)
            .ToList();

        for (var i = 0; i < managers.Count; i++)
        {
            var login = $"manager{i + 1}";
            db.Users.Add(new User
            {
                Login = login,
                PasswordHash = PasswordHasher.Hash(login),
                Role = UserRoles.Manager,
                WorkerId = managers[i].WorkerId
            });
        }

        for (var i = 0; i < foremen.Count; i++)
        {
            var login = $"foreman{i + 1}";
            db.Users.Add(new User
            {
                Login = login,
                PasswordHash = PasswordHasher.Hash(login),
                Role = UserRoles.Foreman,
                WorkerId = foremen[i].WorkerId
            });
        }

        db.SaveChanges();
    }

    // Демо-заявки (все данные вымышленные); добавляются, только если заявок ещё нет
    private static void SeedDemoRequests(AppDbContext db)
    {
        if (db.Requests.Any()) return;

        var typeIds = db.WorkTypes.ToDictionary(w => w.Name, w => w.WorkTypeId);
        var manager = db.Users.OrderBy(u => u.UserId).First(u => u.Role == UserRoles.Manager);
        var now = DateTime.Now;

        db.Requests.AddRange(
            new Request
            {
                ApplicantType = ApplicantTypes.Individual,
                ApplicantName = "Кузнецов Игорь Дмитриевич",
                Phone = "+7 (900) 555-02-01",
                Email = "kuznetsov@example.test",
                ObjectAddress = "пос. Тихие Ключи, ул. Луговая, д. 5",
                WorkTypeId = typeIds["Газификация"],
                Comment = "Жилой дом 120 кв. м, нужен ввод газа",
                CreatedAt = now.AddDays(-3)
            },
            new Request
            {
                ApplicantType = ApplicantTypes.Legal,
                ApplicantName = "ООО «Ольховый Двор»",
                ContactPerson = "Миронова Алла Сергеевна",
                Phone = "+7 (900) 555-02-02",
                Email = "olhovy-dvor@example.test",
                ObjectAddress = "д. Малые Дубки, ул. Заречная, участок 12",
                WorkTypeId = typeIds["Водоснабжение"],
                CreatedAt = now.AddDays(-2)
            },
            new Request
            {
                ApplicantType = ApplicantTypes.Individual,
                ApplicantName = "Беляева Ольга Николаевна",
                Phone = "+7 (900) 555-02-03",
                ObjectAddress = "мкр. Новоречье, ул. Светлая, д. 18",
                WorkTypeId = typeIds["Водоотведение"],
                CreatedAt = now.AddDays(-2).AddHours(3)
            },
            new Request
            {
                ApplicantType = ApplicantTypes.Legal,
                ApplicantName = "ООО «Северный Квартал»",
                ContactPerson = "Тарасов Виктор Петрович",
                Phone = "+7 (900) 555-02-04",
                Email = "sev-kvartal@example.test",
                ObjectAddress = "г. Владимир, ул. Придорожная, зд. 3",
                WorkTypeId = typeIds["Теплоснабжение"],
                Comment = "Нежилое здание, 450 кв. м",
                CreatedAt = now.AddDays(-1)
            },
            new Request
            {
                ApplicantType = ApplicantTypes.Individual,
                ApplicantName = "Фомин Руслан Эдуардович",
                Phone = "+7 (900) 555-02-05",
                ObjectAddress = "пос. Тихие Ключи, ул. Ягодная, д. 21",
                WorkTypeId = typeIds["Газификация"],
                CreatedAt = now.AddDays(-5),
                Status = RequestStatuses.Rejected,
                RejectReason = "Объект расположен вне зоны обслуживания",
                ProcessedByUserId = manager.UserId,
                ProcessedAt = now.AddDays(-4)
            });

        db.SaveChanges();
    }
}