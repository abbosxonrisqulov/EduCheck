using System.Net;
using System.Net.Http.Headers;
using ClosedXML.Excel;
using EduCheck.Application.DTOs.Groups;
using EduCheck.Application.DTOs.Notifications;
using EduCheck.Application.DTOs.Statistics;
using EduCheck.Application.DTOs.Submissions;
using EduCheck.Application.DTOs.Users;
using EduCheck.Domain.Enums;

namespace EduCheck.Tests.Teaching;

/// <summary>9-hafta: bildirishnomalar, til sozlamasi, statistika, reyting va eksport.</summary>
public sealed partial class StudentSubmissionTests
{
    /// <summary>Guruhda ikki talaba: birinchisi 100 ball, ikkinchisi 0 ball oladi.</summary>
    private async Task<(Setup S, string Second, Guid SecondId)> SetupTwoStudentsAsync()
    {
        var s = await SetupAsync();
        var (second, secondId) = await CreateUserAsync("Student");
        await SendAsync<GroupDetailsDto>(HttpMethod.Post, $"/api/v1/groups/{s.GroupId}/members", s.Teacher,
            new AddGroupMembersRequest([secondId]), HttpStatusCode.OK);

        await SubmitInPastAsync(s, "sum");
        await SendAsync<SubmissionSummaryDto>(HttpMethod.Post, $"/api/v1/student/assignments/{s.AssignmentId}/submissions",
            second, new CreateSubmissionRequest("wrong"), HttpStatusCode.Created);
        await ProcessQueueAsync();
        return (s, second, secondId);
    }

    [Fact]
    public async Task Notifications_ListMarkReadAndReadAll_OnlyOwn()
    {
        var s = await SetupAsync();
        var page = await SendAsync<NotificationPageDto>(HttpMethod.Get, "/api/v1/notifications", s.Student, null, HttpStatusCode.OK);
        var published = Assert.Single(page.Items, n => n.Type == NotificationType.AssignmentPublished);
        Assert.False(published.IsRead);
        Assert.Equal(1, page.UnreadCount);

        // Boshqa foydalanuvchi bu bildirishnomani belgilay olmaydi va uning borligini ham bilmaydi.
        await AssertStatusAsync(HttpStatusCode.NotFound, HttpMethod.Post, $"/api/v1/notifications/{published.Id}/read", s.Teacher);

        await AssertStatusAsync(HttpStatusCode.NoContent, HttpMethod.Post, $"/api/v1/notifications/{published.Id}/read", s.Student);
        var count = await SendAsync<UnreadCountDto>(HttpMethod.Get, "/api/v1/notifications/unread-count", s.Student, null, HttpStatusCode.OK);
        Assert.Equal(0, count.UnreadCount);

        await SubmitInPastAsync(s, "sum");
        await ProcessQueueAsync(); // "Urinish tekshirildi" bildirishnomasi
        var unread = await SendAsync<NotificationPageDto>(HttpMethod.Get, "/api/v1/notifications?unreadOnly=true", s.Student, null, HttpStatusCode.OK);
        Assert.Equal(NotificationType.SubmissionGraded, Assert.Single(unread.Items).Type);

        await SendAsync<UnreadCountDto>(HttpMethod.Post, "/api/v1/notifications/read-all", s.Student, null, HttpStatusCode.OK);
        count = await SendAsync<UnreadCountDto>(HttpMethod.Get, "/api/v1/notifications/unread-count", s.Student, null, HttpStatusCode.OK);
        Assert.Equal(0, count.UnreadCount);
    }

    [Fact]
    public async Task PreferredLanguage_IsSavedInProfile()
    {
        var (student, _) = await CreateUserAsync("Student");
        var me = await SendAsync<UserDto>(HttpMethod.Get, "/api/v1/auth/me", student, null, HttpStatusCode.OK);
        Assert.Equal("uz", me.PreferredLanguage);

        var updated = await SendAsync<UserDto>(HttpMethod.Put, "/api/v1/auth/me/language", student, new UpdateLanguageRequest("ru"), HttpStatusCode.OK);
        Assert.Equal("ru", updated.PreferredLanguage);
        me = await SendAsync<UserDto>(HttpMethod.Get, "/api/v1/auth/me", student, null, HttpStatusCode.OK);
        Assert.Equal("ru", me.PreferredLanguage);

        await AssertStatusAsync(HttpStatusCode.BadRequest, HttpMethod.Put, "/api/v1/auth/me/language", student, new UpdateLanguageRequest("de"));
    }

    [Fact]
    public async Task AssignmentStatistics_UseBestAttempt_AndAreTeacherOnly()
    {
        var (s, second, _) = await SetupTwoStudentsAsync();

        var stats = await SendAsync<AssignmentStatisticsDto>(HttpMethod.Get, $"/api/v1/statistics/assignments/{s.AssignmentId}", s.Teacher, null, HttpStatusCode.OK);
        Assert.Equal(2, stats.AssignedStudents);
        Assert.Equal(2, stats.SubmittedStudents);
        Assert.Equal(50m, stats.AverageScore);
        Assert.Equal(50m, stats.MedianScore);
        Assert.Equal(100m, stats.HighestScore);
        Assert.Equal(0m, stats.LowestScore);
        Assert.Equal(1, stats.FullScoreCount);
        Assert.Equal(1, stats.ScoreDistribution[0].Count);
        Assert.Equal(1, stats.ScoreDistribution[4].Count);
        Assert.All(stats.Tests, t => Assert.Equal(50m, t.PassRate));
        Assert.Equal(TestResultStatus.WrongAnswer, Assert.Single(stats.FailureReasons).Status);

        var grades = await SendAsync<AssignmentGradesDto>(HttpMethod.Get, $"/api/v1/statistics/assignments/{s.AssignmentId}/grades", s.Teacher, null, HttpStatusCode.OK);
        Assert.Equal(2, grades.Rows.Count);
        Assert.Contains(grades.Rows, r => r.StudentId == s.StudentId && r.BestScore == 100m && r.Attempts == 1);

        var (otherTeacher, _) = await CreateUserAsync("Teacher");
        await AssertStatusAsync(HttpStatusCode.Forbidden, HttpMethod.Get, $"/api/v1/statistics/assignments/{s.AssignmentId}", otherTeacher);
        await AssertStatusAsync(HttpStatusCode.Forbidden, HttpMethod.Get, $"/api/v1/statistics/assignments/{s.AssignmentId}", second);
    }

    [Fact]
    public async Task GroupRating_RanksStudents_AndStudentSeesOnlyOwnRank()
    {
        var (s, second, secondId) = await SetupTwoStudentsAsync();

        var rating = await SendAsync<GroupRatingDto>(HttpMethod.Get, $"/api/v1/statistics/groups/{s.GroupId}/rating", s.Teacher, null, HttpStatusCode.OK);
        Assert.Single(rating.Assignments);
        Assert.Equal(100m, rating.MaxTotal);
        Assert.Equal([s.StudentId, secondId], rating.Rows.Select(r => r.StudentId));
        Assert.Equal([1, 2], rating.Rows.Select(r => r.Rank));
        Assert.Equal(100m, rating.Rows[0].Percent);

        // Boshqa o'qituvchi guruhni ko'rsa ham, o'z fanidan topshiriq bo'lmagani uchun ballar ko'rinmaydi.
        var (otherTeacher, _) = await CreateUserAsync("Teacher");
        var foreign = await SendAsync<GroupRatingDto>(HttpMethod.Get, $"/api/v1/statistics/groups/{s.GroupId}/rating", otherTeacher, null, HttpStatusCode.OK);
        Assert.Empty(foreign.Assignments);
        Assert.All(foreign.Rows, r => Assert.Equal(0m, r.Total));

        await AssertStatusAsync(HttpStatusCode.Forbidden, HttpMethod.Get, $"/api/v1/statistics/groups/{s.GroupId}/rating", s.Student);

        var me = await SendAsync<StudentStatisticsDto>(HttpMethod.Get, "/api/v1/statistics/me", second, null, HttpStatusCode.OK);
        Assert.Equal(1, me.Assignments);
        Assert.Equal(1, me.Completed);
        Assert.Equal(0m, me.Percent);
        var rank = Assert.Single(me.Ranks);
        Assert.Equal((2, 2), (rank.Rank, rank.Of));
    }

    [Fact]
    public async Task Exports_ProduceRealExcelAndPdf()
    {
        var (s, _, _) = await SetupTwoStudentsAsync();

        var xlsx = await DownloadAsync($"/api/v1/statistics/assignments/{s.AssignmentId}/grades/export?format=xlsx", s.Teacher);
        Assert.Equal("application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", xlsx.ContentType);
        using (var workbook = new XLWorkbook(new MemoryStream(xlsx.Bytes)))
        {
            var sheet = workbook.Worksheet(1);
            Assert.Contains("Yig'indi", sheet.Cell(1, 1).GetString());
            Assert.Equal("Talaba", sheet.Cell(4, 2).GetString());
            Assert.Equal(2, sheet.RangeUsed()!.RowCount() - 4); // sarlavha (1-4 qatorlar) dan keyin 2 ta talaba
        }

        var pdf = await DownloadAsync($"/api/v1/statistics/groups/{s.GroupId}/rating/export?format=pdf", s.Teacher);
        Assert.Equal("application/pdf", pdf.ContentType);
        Assert.Equal("%PDF", System.Text.Encoding.ASCII.GetString(pdf.Bytes, 0, 4));

        var response = await SendAsync(HttpMethod.Get, $"/api/v1/statistics/groups/{s.GroupId}/rating/export?format=pdf", s.Student);
        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task Overview_IsAdminOnly()
    {
        var (s, _, _) = await SetupTwoStudentsAsync();
        var admin = await LoginAsync(Auth.AuthApiFactory.AdminEmail, Auth.AuthApiFactory.AdminPassword);
        var overview = await SendAsync<OverviewDto>(HttpMethod.Get, "/api/v1/statistics/overview", admin, null, HttpStatusCode.OK);
        Assert.True(overview.Students >= 2);
        Assert.True(overview.TotalSubmissions >= 2);
        Assert.Equal(14, overview.SubmissionsPerDay.Count);
        await AssertStatusAsync(HttpStatusCode.Forbidden, HttpMethod.Get, "/api/v1/statistics/overview", s.Teacher);
    }

    private async Task<(byte[] Bytes, string? ContentType)> DownloadAsync(string url, string token)
    {
        var request = new HttpRequestMessage(HttpMethod.Get, url);
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        var response = await _client.SendAsync(request);
        var bytes = await response.Content.ReadAsByteArrayAsync();
        Assert.True(response.IsSuccessStatusCode, $"{url}: {response.StatusCode}");
        return (bytes, response.Content.Headers.ContentType?.MediaType);
    }
}
