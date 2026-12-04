using System.Net;
using ClosedXML.Excel;
using EduCheck.Application.DTOs.Groups;
using EduCheck.Application.DTOs.Submissions;
using EduCheck.Application.DTOs.Users;
using EduCheck.Domain.Enums;

namespace EduCheck.Tests.Teaching;

/// <summary>10-hafta: noto'g'ri kod, resurs limitlari, kechikish va boshqa foydalanuvchi ma'lumotlariga kirish.</summary>
public sealed partial class StudentSubmissionTests
{
    [Theory]
    [InlineData("tle", TestResultStatus.TimeLimitExceeded)]
    [InlineData("mle", TestResultStatus.MemoryLimitExceeded)]
    [InlineData("runtime-error", TestResultStatus.RuntimeError)]
    [InlineData("compile-error", TestResultStatus.CompilationError)]
    public async Task ResourceLimitsAndBrokenCode_GetZeroAndCorrectStatus(string code, TestResultStatus expected)
    {
        var s = await SetupAsync();
        var submission = await SubmitInPastAsync(s, code);
        await ProcessQueueAsync();

        var details = await GetSubmissionAsync(s.Student, submission.Id);
        Assert.Equal(SubmissionStatus.Completed, details.Status);
        Assert.Equal(0m, details.Grade!.FinalScore);
        Assert.All(details.Results, r => Assert.Equal(expected, r.Status));
    }

    [Fact]
    public async Task LateSubmission_IsRejectedAfterDeadline()
    {
        var s = await SetupAsync();
        factory.Clock.Offset = TimeSpan.FromDays(4); // muddat 3 kun
        try
        {
            var response = await SendAsync(HttpMethod.Post, $"/api/v1/student/assignments/{s.AssignmentId}/submissions", s.Student,
                new CreateSubmissionRequest("sum"));
            var text = await response.Content.ReadAsStringAsync();
            Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
            Assert.Contains("muddati tugagan", text);

            var details = await SendAsync<StudentAssignmentDetailsDto>(HttpMethod.Get, $"/api/v1/student/assignments/{s.AssignmentId}",
                s.Student, null, HttpStatusCode.OK);
            Assert.False(details.CanSubmit);
        }
        finally
        {
            factory.Clock.Offset = TimeSpan.Zero;
        }
    }

    [Fact]
    public async Task OtherStudentsAndTeachers_CannotSeeSubmission()
    {
        var s = await SetupAsync();
        var submission = await SubmitInPastAsync(s, "sum");
        var (otherStudent, _) = await CreateUserAsync("Student");
        var (otherTeacher, _) = await CreateUserAsync("Teacher");

        foreach (var token in new[] { otherStudent, otherTeacher })
        {
            await AssertStatusAsync(HttpStatusCode.Forbidden, HttpMethod.Get, $"/api/v1/submissions/{submission.Id}", token);
            await AssertStatusAsync(HttpStatusCode.Forbidden, HttpMethod.Get, $"/api/v1/submissions/{submission.Id}/ai-feedback", token);
        }

        await AssertStatusAsync(HttpStatusCode.Forbidden, HttpMethod.Put, $"/api/v1/submissions/{submission.Id}/grade", otherTeacher,
            new OverrideGradeRequest(100, "hack"));
        // Talaba o'qituvchi endpointlariga kira olmaydi (o'z urinishiga ham baho qo'ya olmaydi).
        await AssertStatusAsync(HttpStatusCode.Forbidden, HttpMethod.Put, $"/api/v1/submissions/{submission.Id}/grade", s.Student,
            new OverrideGradeRequest(100, null));
    }

    [Fact]
    public async Task ExcelExport_DoesNotEvaluateFormulasFromUserData()
    {
        var s = await SetupAsync();
        var admin = await LoginAsync(Auth.AuthApiFactory.AdminEmail, Auth.AuthApiFactory.AdminPassword);
        var email = $"formula-{Guid.NewGuid():N}@test.local";
        var evil = await SendAsync<UserDto>(HttpMethod.Post, "/api/v1/users", admin,
            new { email, password = "Password123", firstName = "=HYPERLINK(\"http://evil\",\"x\")", lastName = "+1", role = "Student" },
            HttpStatusCode.Created);
        await SendAsync<GroupDetailsDto>(HttpMethod.Post, $"/api/v1/groups/{s.GroupId}/members", s.Teacher,
            new AddGroupMembersRequest([evil.Id]), HttpStatusCode.OK);

        var file = await DownloadAsync($"/api/v1/statistics/assignments/{s.AssignmentId}/grades/export?format=xlsx", s.Teacher);
        using var workbook = new XLWorkbook(new MemoryStream(file.Bytes));
        var cells = workbook.Worksheet(1).CellsUsed().ToList();
        Assert.DoesNotContain(cells, c => c.HasFormula);
        Assert.Contains(cells, c => c.GetString().Contains("=HYPERLINK"));
    }
}
