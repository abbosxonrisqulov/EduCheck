using System.Net;
using EduCheck.Application.DTOs.Analytics;
using EduCheck.Application.DTOs.Assignments;
using EduCheck.Application.DTOs.Calendar;
using EduCheck.Application.DTOs.Gamification;
using EduCheck.Application.DTOs.Groups;
using EduCheck.Application.DTOs.Notifications;
using EduCheck.Application.DTOs.Similarity;
using EduCheck.Application.DTOs.Submissions;
using EduCheck.Application.Services;
using EduCheck.Domain.Enums;
using Microsoft.Extensions.DependencyInjection;

namespace EduCheck.Tests.Teaching;

/// <summary>Yangi funksiyalar: kengaytirilgan analitika, kod o'xshashligi, gamifikatsiya va kalendar.</summary>
public sealed partial class StudentSubmissionTests
{
    // ---------- Kengaytirilgan analitika ----------

    [Fact]
    public async Task Analytics_ShowTopicsDifficultyHardTestsAndGroups()
    {
        var (s, second, _) = await SetupTwoStudentsAsync();

        // Topshiriqqa mavzu biriktiramiz.
        var dto = await SendAsync<AssignmentDto>(HttpMethod.Get, $"/api/v1/assignments/{s.AssignmentId}", s.Teacher, null, HttpStatusCode.OK);
        var updated = await SendAsync<AssignmentDto>(HttpMethod.Put, $"/api/v1/assignments/{s.AssignmentId}", s.Teacher,
            new SaveAssignmentRequest(dto.SubjectId, dto.Title, dto.Description, dto.Language, dto.Difficulty, dto.DueAtUtc, dto.MaxScore,
                dto.MaxAttempts, dto.TimeLimitMs, dto.MemoryLimitKb, dto.Groups.Select(g => g.GroupId).ToList(), "  Sikllar "), HttpStatusCode.OK);
        Assert.Equal("Sikllar", updated.Topic);

        var a = await SendAsync<AnalyticsDto>(HttpMethod.Get, $"/api/v1/statistics/analytics?groupId={s.GroupId}", s.Teacher, null, HttpStatusCode.OK);
        Assert.Equal(1, a.Summary.Assignments);
        Assert.Equal(2, a.Summary.Students);
        Assert.Equal(50m, a.Summary.AveragePercent);
        Assert.Equal(100m, a.Summary.CompletionRate);

        var topic = Assert.Single(a.Topics);
        Assert.Equal("Sikllar", topic.Topic);
        Assert.Equal(50m, topic.AveragePercent);
        Assert.Equal(2, topic.FailedTests);
        Assert.Equal(50m, topic.FailedTestRate);
        Assert.Equal(TestResultStatus.WrongAnswer, topic.MostCommonError);

        var assignment = Assert.Single(a.Assignments);
        Assert.Equal(AssignmentDifficulty.Easy, assignment.DeclaredDifficulty);
        Assert.Equal(AssignmentDifficulty.Medium, assignment.ActualDifficulty); // 50% → o'rta
        Assert.Equal(50m, assignment.FullScoreRate);

        Assert.Equal(2, a.HardestTests.Count);
        Assert.All(a.HardestTests, t => Assert.Equal(50m, t.PassRate));

        var group = Assert.Single(a.Groups);
        Assert.Equal((2, 50m, 100m, 1), (group.Students, group.AveragePercent, group.CompletionRate, group.FullScores));

        // Boshqa o'qituvchi bu topshiriqni ko'rmaydi, talabaga esa analitika yopiq.
        var (otherTeacher, _) = await CreateUserAsync("Teacher");
        var foreign = await SendAsync<AnalyticsDto>(HttpMethod.Get, "/api/v1/statistics/analytics", otherTeacher, null, HttpStatusCode.OK);
        Assert.Empty(foreign.Assignments);
        await AssertStatusAsync(HttpStatusCode.Forbidden, HttpMethod.Get, "/api/v1/statistics/analytics", second);
        await AssertStatusAsync(HttpStatusCode.NotFound, HttpMethod.Get, $"/api/v1/statistics/analytics?groupId={Guid.NewGuid()}", s.Teacher);
    }

    [Fact]
    public void ActualDifficulty_FollowsAverageScore()
    {
        Assert.Null(AnalyticsService.ActualDifficulty(null));
        Assert.Equal(AssignmentDifficulty.Easy, AnalyticsService.ActualDifficulty(75));
        Assert.Equal(AssignmentDifficulty.Medium, AnalyticsService.ActualDifficulty(50));
        Assert.Equal(AssignmentDifficulty.Hard, AnalyticsService.ActualDifficulty(49.9m));
    }

    // ---------- Kod o'xshashligi ----------

    private const string OriginalCode = """
        # ikki sonning yig'indisi
        a, b = map(int, input().split())
        total = 0
        for x in [a, b]:
            if x > 0:
                total += x
            else:
                total -= -x
        print(total)
        """;

    // Faqat nomlar va izohlar o'zgartirilgan nusxa.
    private const string RenamedCode = """
        first, second = map(int, input().split())
        s = 0
        for item in [first, second]:
            if item > 0:
                s += item  # musbat
            else:
                s -= -item
        print(s)
        """;

    private const string DifferentCode = """
        import sys
        data = sys.stdin.read().split()
        numbers = list(map(int, data))
        result = sum(numbers)
        while result > 1000000:
            result = result % 1000000
        print(str(result).strip())
        """;

    [Fact]
    public async Task Similarity_FlagsRenamedCopy_ForTeacherOnly()
    {
        var s = await SetupAsync();
        var (second, secondId) = await CreateUserAsync("Student");
        var (third, thirdId) = await CreateUserAsync("Student");
        var (fourth, fourthId) = await CreateUserAsync("Student");
        await SendAsync<GroupDetailsDto>(HttpMethod.Post, $"/api/v1/groups/{s.GroupId}/members", s.Teacher,
            new AddGroupMembersRequest([secondId, thirdId, fourthId]), HttpStatusCode.OK);

        await SubmitInPastAsync(s, OriginalCode);
        foreach (var (token, code) in new[] { (second, RenamedCode), (third, DifferentCode), (fourth, "print(1)") })
        {
            await SendAsync<SubmissionSummaryDto>(HttpMethod.Post, $"/api/v1/student/assignments/{s.AssignmentId}/submissions",
                token, new CreateSubmissionRequest(code), HttpStatusCode.Created);
        }

        var report = await SendAsync<SimilarityReportDto>(HttpMethod.Get, $"/api/v1/assignments/{s.AssignmentId}/similarity", s.Teacher, null, HttpStatusCode.OK);
        Assert.Equal(3, report.ComparedSubmissions);
        Assert.Equal(1, report.SkippedShort); // "print(1)" juda qisqa
        var pair = Assert.Single(report.Pairs);
        Assert.Equal(SimilarityLevel.High, pair.Level);
        Assert.True(pair.Similarity >= 85, $"o'xshashlik {pair.Similarity}%");
        Assert.Equal(new[] { s.StudentId, secondId }.Order(), new[] { pair.First.StudentId, pair.Second.StudentId }.Order());

        var all = await SendAsync<SimilarityReportDto>(HttpMethod.Get, $"/api/v1/assignments/{s.AssignmentId}/similarity?minSimilarity=1",
            s.Teacher, null, HttpStatusCode.OK);
        Assert.True(all.Pairs.Count >= 1);
        Assert.All(all.Pairs.Where(p => p.First.StudentId == thirdId || p.Second.StudentId == thirdId), p => Assert.True(p.Similarity < 60));

        var compare = await SendAsync<SimilarityComparisonDto>(HttpMethod.Get,
            $"/api/v1/assignments/{s.AssignmentId}/similarity/compare?first={pair.First.SubmissionId}&second={pair.Second.SubmissionId}",
            s.Teacher, null, HttpStatusCode.OK);
        Assert.NotEmpty(compare.FirstLines);
        Assert.NotEmpty(compare.SecondLines);
        Assert.Equal(pair.Similarity, compare.Similarity);

        var (otherTeacher, _) = await CreateUserAsync("Teacher");
        await AssertStatusAsync(HttpStatusCode.Forbidden, HttpMethod.Get, $"/api/v1/assignments/{s.AssignmentId}/similarity", otherTeacher);
        await AssertStatusAsync(HttpStatusCode.Forbidden, HttpMethod.Get, $"/api/v1/assignments/{s.AssignmentId}/similarity", second);
        await AssertStatusAsync(HttpStatusCode.NotFound, HttpMethod.Get,
            $"/api/v1/assignments/{s.AssignmentId}/similarity/compare?first={pair.First.SubmissionId}&second={Guid.NewGuid()}", s.Teacher);
    }

    // ---------- Gamifikatsiya ----------

    [Fact]
    public async Task Gamification_AwardsXpLevelAndBadges()
    {
        var s = await SetupAsync();
        var empty = await SendAsync<GamificationDto>(HttpMethod.Get, "/api/v1/gamification/me", s.Student, null, HttpStatusCode.OK);
        Assert.Equal((0, 1, 1, 0), (empty.Xp, empty.Level, empty.TotalAssignments, empty.CompletedAssignments));
        Assert.All(empty.Badges, b => Assert.False(b.Earned));

        await SubmitInPastAsync(s, "sum");
        await ProcessQueueAsync();

        var me = await SendAsync<GamificationDto>(HttpMethod.Get, "/api/v1/gamification/me", s.Student, null, HttpStatusCode.OK);
        // 100 (ball) + 25 (to'liq ball) + 15 (birinchi urinish) + 10 (muddatida); oson topshiriq: qiyinlik bonusi yo'q.
        Assert.Equal(150, me.Xp);
        Assert.Equal(2, me.Level);
        Assert.Equal((100, 300), (me.LevelStartXp, me.NextLevelXp));
        Assert.Equal((1, 1), (me.CompletedAssignments, me.FullScores));
        Assert.Equal(1, me.CurrentStreakDays);
        Assert.True(me.Badges.Single(b => b.Code == "first_steps").Earned);
        Assert.True(me.Badges.Single(b => b.Code == "first_full_score").Earned);
        var firstTry = me.Badges.Single(b => b.Code == "first_try");
        Assert.Equal((false, 1, 3), (firstTry.Earned, firstTry.Progress, firstTry.Target));
        Assert.Equal(150, Assert.Single(me.Recent).Xp);

        await AssertStatusAsync(HttpStatusCode.Forbidden, HttpMethod.Get, "/api/v1/gamification/me", s.Teacher);
    }

    [Theory]
    [InlineData(0, 1)]
    [InlineData(99, 1)]
    [InlineData(100, 2)]
    [InlineData(299, 2)]
    [InlineData(300, 3)]
    [InlineData(1000, 5)]
    public void Levels_GrowQuadratically(int xp, int level) => Assert.Equal(level, GamificationService.LevelFor(xp));

    [Fact]
    public void Streak_CountsConsecutiveDaysEndingTodayOrYesterday()
    {
        var today = new DateOnly(2026, 12, 10);
        Assert.Equal(0, GamificationService.CurrentStreak([], today));
        Assert.Equal(3, GamificationService.CurrentStreak([today.AddDays(-5), today.AddDays(-2), today.AddDays(-1), today], today));
        Assert.Equal(2, GamificationService.CurrentStreak([today.AddDays(-2), today.AddDays(-1)], today));
        Assert.Equal(0, GamificationService.CurrentStreak([today.AddDays(-3), today.AddDays(-2)], today));
    }

    // ---------- Kalendar ----------

    private static string Range(DateTime from, DateTime to) => $"from={from:O}&to={to:O}";

    [Fact]
    public async Task Calendar_ShowsDeadlinesAndEvents_WithPermissions()
    {
        var s = await SetupAsync();
        var from = DateTime.UtcNow.AddDays(-1);
        var to = DateTime.UtcNow.AddDays(10);

        var exam = await SendAsync<CalendarEventDto>(HttpMethod.Post, "/api/v1/calendar/events", s.Teacher,
            new SaveCalendarEventRequest("Oraliq nazorat", "1–3 mavzular", CalendarEventType.Exam, DateTime.UtcNow.AddDays(2),
                DateTime.UtcNow.AddDays(2).AddHours(2), s.GroupId, null), HttpStatusCode.Created);
        Assert.Equal(CalendarEventType.Exam, exam.Type);

        var items = await SendAsync<List<CalendarItemDto>>(HttpMethod.Get, $"/api/v1/calendar?{Range(from, to)}", s.Student, null, HttpStatusCode.OK);
        var deadline = Assert.Single(items, i => i.Kind == CalendarItemKind.Deadline);
        Assert.Equal((s.AssignmentId, false), (deadline.AssignmentId!.Value, deadline.Completed!.Value));
        var examItem = Assert.Single(items, i => i.Kind == CalendarItemKind.Exam);
        Assert.False(examItem.CanEdit);

        // Talaba guruh hodisasini yarata olmaydi, lekin shaxsiy eslatma qo'sha oladi.
        await AssertStatusAsync(HttpStatusCode.Forbidden, HttpMethod.Post, "/api/v1/calendar/events", s.Student,
            new SaveCalendarEventRequest("Soxta", null, CalendarEventType.Exam, DateTime.UtcNow.AddDays(1), null, s.GroupId, null));
        var personal = await SendAsync<CalendarEventDto>(HttpMethod.Post, "/api/v1/calendar/events", s.Student,
            new SaveCalendarEventRequest("Takrorlash", null, CalendarEventType.Reminder, DateTime.UtcNow.AddDays(1), null, null, null),
            HttpStatusCode.Created);
        await AssertStatusAsync(HttpStatusCode.BadRequest, HttpMethod.Post, "/api/v1/calendar/events", s.Student,
            new SaveCalendarEventRequest("Xato", null, CalendarEventType.Other, DateTime.UtcNow.AddDays(2), DateTime.UtcNow.AddDays(1), null, null));

        // O'qituvchi talabaning shaxsiy hodisasini ko'rmaydi va o'zgartira olmaydi; talaba o'qituvchinikini o'zgartira olmaydi.
        var teacherItems = await SendAsync<List<CalendarItemDto>>(HttpMethod.Get, $"/api/v1/calendar?{Range(from, to)}", s.Teacher, null, HttpStatusCode.OK);
        Assert.DoesNotContain(teacherItems, i => i.EventId == personal.Id);
        Assert.Contains(teacherItems, i => i.Kind == CalendarItemKind.Deadline && i.AssignmentId == s.AssignmentId);
        Assert.True(Assert.Single(teacherItems, i => i.EventId == exam.Id).CanEdit);
        await AssertStatusAsync(HttpStatusCode.NotFound, HttpMethod.Delete, $"/api/v1/calendar/events/{personal.Id}", s.Teacher);
        await AssertStatusAsync(HttpStatusCode.Forbidden, HttpMethod.Delete, $"/api/v1/calendar/events/{exam.Id}", s.Student);

        // Yechim yuborilgach, muddat "bajarilgan" deb belgilanadi.
        await SubmitInPastAsync(s, "sum");
        items = await SendAsync<List<CalendarItemDto>>(HttpMethod.Get, $"/api/v1/calendar?{Range(from, to)}", s.Student, null, HttpStatusCode.OK);
        Assert.True(Assert.Single(items, i => i.Kind == CalendarItemKind.Deadline).Completed);

        await AssertStatusAsync(HttpStatusCode.NoContent, HttpMethod.Delete, $"/api/v1/calendar/events/{exam.Id}", s.Teacher);
        await AssertStatusAsync(HttpStatusCode.BadRequest, HttpMethod.Get, $"/api/v1/calendar?{Range(from, from.AddDays(200))}", s.Student);
    }

    [Fact]
    public async Task Calendar_SendsOneReminderBeforeEvent()
    {
        var s = await SetupAsync();
        await SendAsync<CalendarEventDto>(HttpMethod.Post, "/api/v1/calendar/events", s.Teacher,
            new SaveCalendarEventRequest("Dars: massivlar", null, CalendarEventType.Lesson, DateTime.UtcNow.AddHours(2), null, s.GroupId, null),
            HttpStatusCode.Created);

        int sent;
        using (var scope = factory.Services.CreateScope())
        {
            sent = await scope.ServiceProvider.GetRequiredService<ICalendarService>().SendEventRemindersAsync();
        }

        Assert.True(sent >= 2, $"yuborildi: {sent}"); // talaba va o'qituvchi
        using (var scope = factory.Services.CreateScope())
        {
            Assert.Equal(0, await scope.ServiceProvider.GetRequiredService<ICalendarService>().SendEventRemindersAsync());
        }

        var page = await SendAsync<NotificationPageDto>(HttpMethod.Get, "/api/v1/notifications", s.Student, null, HttpStatusCode.OK);
        var reminder = Assert.Single(page.Items, n => n.Type == NotificationType.EventReminder);
        Assert.Contains("massivlar", reminder.Title);
    }
}
