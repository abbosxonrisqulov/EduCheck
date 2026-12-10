using EduCheck.Application.Interfaces.Auth;
using EduCheck.Application.Services;
using EduCheck.Domain.Entities;
using EduCheck.Domain.Enums;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace EduCheck.Infrastructure.Persistence;

/// <summary>
/// Faqat Development uchun namunaviy ma'lumotlar: 1 fan, 3 guruh, har birida 15 talaba
/// va guruhlarga e'lon qilingan bitta topshiriq (ochiq va yashirin testlar bilan).
/// Qayta ishga tushirilsa takror yaratmaydi: bor yozuvlar tegilmaydi, faqat yetishmayotganlari qo'shiladi.
/// Yoqish: dotnet run --project EduCheck.API -- --Seed:Demo=true
/// </summary>
internal static class DemoDataSeeder
{
    public const string StudentPassword = "Talaba12345";
    public const string TeacherPassword = "Oqituvchi12345";
    public const string DemoTeacherEmail = "oqituvchi@educheck.local";
    public const int StudentsPerGroup = 15;

    private const string SubjectCode = "DEMO-PY101";
    private const string AssignmentTitle = "Ikki sonning yig'indisi";
    private static readonly string[] GroupNames = ["DEMO-IT-101", "DEMO-IT-102", "DEMO-IT-103"];

    private static readonly string[] MaleFirstNames =
    [
        "Azizbek", "Jasur", "Sardor", "Bekzod", "Doniyor", "Shohruh", "Otabek", "Javohir", "Akmal", "Islom",
        "Sherzod", "Behruz", "Asilbek", "Jahongir", "Ulug'bek", "Abdulloh", "Muhammadali", "Firdavs", "Diyorbek",
        "Temur", "Elyor", "Nodirbek", "Sanjar"
    ];

    private static readonly string[] FemaleFirstNames =
    [
        "Madina", "Dilnoza", "Zarina", "Nilufar", "Sevara", "Malika", "Gulnoza", "Shahnoza", "Mohinur", "Kamola",
        "Dildora", "Munisa", "Sabina", "Feruza", "Mubina", "Ozoda", "Nigora", "Laylo", "Durdona", "Robiya",
        "Xadicha", "Shaxzoda"
    ];

    private static readonly string[] LastNames =
    [
        "Karimov", "Rahimov", "Toshmatov", "Aliyev", "Yusupov", "Ergashev", "Abdullayev", "Qodirov", "Nazarov",
        "Mirzayev", "Sobirov", "Hasanov", "Xolmatov", "Ismoilov", "Saidov", "Jo'rayev", "Tursunov", "Umarov",
        "Normatov", "Rustamov", "Usmonov", "Ibragimov", "Olimov"
    ];

    public static async Task SeedAsync(
        ApplicationDbContext db,
        IPasswordHasher hasher,
        SeedOptions options,
        ILogger logger,
        CancellationToken ct)
    {
        var now = DateTime.UtcNow;
        var teacher = await ResolveTeacherAsync(db, hasher, options, logger, ct);

        var subject = await db.Subjects.FirstOrDefaultAsync(s => s.Code == SubjectCode, ct);
        if (subject is null)
        {
            subject = new Subject
            {
                Name = "Dasturlash asoslari (Python)",
                Code = SubjectCode,
                Description = "Demo fan: Python tilida dasturlash asoslari.",
                TeacherId = teacher.Id
            };
            db.Subjects.Add(subject);
        }

        // Talaba parolining xeshi bitta hisoblanadi (PBKDF2 sekin, 45 marta takrorlash shart emas).
        var studentHash = hasher.Hash(StudentPassword);
        var groups = new List<Group>();
        var studentNumber = 0;

        foreach (var (groupName, groupIndex) in GroupNames.Select((n, i) => (n, i)))
        {
            var group = await db.Groups.Include(g => g.Members).FirstOrDefaultAsync(g => g.Name == groupName, ct);
            if (group is null)
            {
                group = new Group
                {
                    Name = groupName,
                    Description = $"Demo guruh #{groupIndex + 1}",
                    AcademicYear = (short)now.Year,
                    CuratorId = teacher.Id
                };
                db.Groups.Add(group);
            }

            groups.Add(group);

            for (var i = 0; i < StudentsPerGroup; i++)
            {
                studentNumber++;
                var student = await EnsureStudentAsync(db, studentNumber, studentHash, ct);

                if (group.Members.All(m => m.UserId != student.Id))
                {
                    group.Members.Add(new GroupMember { Group = group, UserId = student.Id, User = student });
                }

                var enrolled = await db.Enrollments.AnyAsync(e => e.SubjectId == subject.Id && e.StudentId == student.Id, ct)
                               || db.Enrollments.Local.Any(e => e.SubjectId == subject.Id && e.StudentId == student.Id);
                if (!enrolled)
                {
                    db.Enrollments.Add(new Enrollment { Subject = subject, SubjectId = subject.Id, Student = student, StudentId = student.Id });
                }
            }
        }

        var assignmentExists = await db.Assignments.AnyAsync(a => a.SubjectId == subject.Id && a.Title == AssignmentTitle, ct);
        if (!assignmentExists)
        {
            var assignment = new Assignment
            {
                Subject = subject,
                SubjectId = subject.Id,
                CreatedById = teacher.Id,
                Title = AssignmentTitle,
                Description =
                    "Bir qatorda bo'sh joy bilan ajratilgan ikkita butun son a va b beriladi. " +
                    "Ularning yig'indisini chiqaring.\n\n" +
                    "Kirish: a b (-10^9 ≤ a, b ≤ 10^9)\n" +
                    "Chiqish: a + b\n\n" +
                    "Misol:\nKirish: 2 3\nChiqish: 5",
                Topic = "Kirish va chiqish",
                Language = ProgrammingLanguage.Python,
                Difficulty = AssignmentDifficulty.Easy,
                DueAtUtc = now.Date.AddDays(14).AddHours(18),
                MaxScore = 100,
                MaxAttempts = 0
            };

            var tests = new (string Input, string Output, bool Hidden)[]
            {
                ("2 3", "5", false),
                ("10 -4", "6", false),
                ("-5 5", "0", true),
                ("1000000000 1000000000", "2000000000", true),
                ("-7 -8", "-15", true)
            };
            for (var i = 0; i < tests.Length; i++)
            {
                assignment.TestCases.Add(new TestCase
                {
                    Input = tests[i].Input,
                    ExpectedOutput = tests[i].Output,
                    IsHidden = tests[i].Hidden,
                    Weight = 1,
                    OrderIndex = i
                });
            }

            foreach (var group in groups)
            {
                assignment.AssignmentGroups.Add(new AssignmentGroup { Group = group, GroupId = group.Id });
            }

            assignment.Publish(now);
            db.Assignments.Add(assignment);

            // Haqiqiy e'londagidek talabalarga bildirishnoma.
            var studentIds = groups.SelectMany(g => g.Members).Select(m => m.UserId).Distinct();
            foreach (var studentId in studentIds)
            {
                db.Notifications.Add(new Notification
                {
                    UserId = studentId,
                    Type = NotificationType.AssignmentPublished,
                    Title = "Yangi topshiriq",
                    Message = $"\"{assignment.Title}\" e'lon qilindi. Muddat: {assignment.DueAtUtc:yyyy-MM-dd HH:mm} (UTC).",
                    Link = $"/student/assignments/{assignment.Id}"
                });
            }
        }

        await db.SaveChangesAsync(ct);
        logger.LogInformation(
            "Demo ma'lumotlar tayyor: fan {Subject}, guruhlar {Groups}, {Count} talaba (talaba01..talaba{Last}@educheck.local, parol {Password}), o'qituvchi {Teacher}",
            SubjectCode, string.Join(", ", GroupNames), studentNumber, studentNumber.ToString("00"), StudentPassword, teacher.Email);
    }

    private static async Task<User> ResolveTeacherAsync(
        ApplicationDbContext db, IPasswordHasher hasher, SeedOptions options, ILogger logger, CancellationToken ct)
    {
        if (!string.IsNullOrWhiteSpace(options.DemoTeacherEmail))
        {
            var normalized = AuthService.NormalizeEmail(options.DemoTeacherEmail);
            var existing = await db.Users.FirstOrDefaultAsync(u => u.NormalizedEmail == normalized, ct);
            if (existing is { RoleId: UserRole.Teacher or UserRole.Admin })
            {
                return existing;
            }

            logger.LogWarning(
                "Seed:DemoTeacherEmail ({Email}) bo'yicha o'qituvchi topilmadi (yoki roli o'qituvchi emas). Demo o'qituvchi ishlatiladi: {Demo}",
                options.DemoTeacherEmail, DemoTeacherEmail);
        }

        var demoNormalized = AuthService.NormalizeEmail(DemoTeacherEmail);
        var teacher = await db.Users.FirstOrDefaultAsync(u => u.NormalizedEmail == demoNormalized, ct);
        if (teacher is not null)
        {
            return teacher;
        }

        teacher = new User
        {
            Email = DemoTeacherEmail,
            NormalizedEmail = demoNormalized,
            PasswordHash = hasher.Hash(TeacherPassword),
            FirstName = "Rustam",
            LastName = "Qosimov",
            RoleId = UserRole.Teacher
        };
        db.Users.Add(teacher);
        return teacher;
    }

    private static async Task<User> EnsureStudentAsync(ApplicationDbContext db, int number, string passwordHash, CancellationToken ct)
    {
        var email = $"talaba{number:00}@educheck.local";
        var normalized = AuthService.NormalizeEmail(email);
        var student = await db.Users.FirstOrDefaultAsync(u => u.NormalizedEmail == normalized, ct);
        if (student is not null)
        {
            return student;
        }

        // Ism-familiyalar tartibli tanlanadi, shuning uchun har safar bir xil chiqadi.
        var female = number % 2 == 0;
        var firstNames = female ? FemaleFirstNames : MaleFirstNames;
        var firstName = firstNames[(number / 2) % firstNames.Length];
        var lastName = LastNames[(number * 7) % LastNames.Length];
        if (female)
        {
            lastName += "a"; // Karimov -> Karimova
        }

        student = new User
        {
            Email = email,
            NormalizedEmail = normalized,
            PasswordHash = passwordHash,
            FirstName = firstName,
            LastName = lastName,
            RoleId = UserRole.Student
        };
        db.Users.Add(student);
        return student;
    }
}
