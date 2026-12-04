using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using EduCheck.Application.DTOs.Assignments;
using EduCheck.Application.DTOs.Auth;
using EduCheck.Application.DTOs.Groups;
using EduCheck.Application.DTOs.Subjects;
using EduCheck.Application.DTOs.Submissions;
using EduCheck.Application.DTOs.Users;
using EduCheck.Domain.Enums;
using EduCheck.Tests.Auth;

namespace EduCheck.Tests.Teaching;

/// <summary>6-hafta: talaba kabineti va yechim yuborish.</summary>
public sealed class StudentSubmissionTests(AuthApiFactory factory) : IClassFixture<AuthApiFactory>
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter() }
    };

    private readonly HttpClient _client = factory.CreateClient();

    private async Task<string> LoginAsync(string email, string password)
    {
        var response = await _client.PostAsJsonAsync("/api/v1/auth/login", new LoginRequest(email, password));
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        return (await response.Content.ReadFromJsonAsync<AuthResponse>(Json))!.AccessToken;
    }

    private async Task<(string Token, Guid Id)> CreateUserAsync(string role)
    {
        var admin = await LoginAsync(AuthApiFactory.AdminEmail, AuthApiFactory.AdminPassword);
        var email = $"{role.ToLowerInvariant()}-{Guid.NewGuid():N}@test.local";
        var created = await SendAsync<UserDto>(HttpMethod.Post, "/api/v1/users", admin,
            new { email, password = "Password123", firstName = "Ism", lastName = "Familiya", role }, HttpStatusCode.Created);
        return (await LoginAsync(email, "Password123"), created.Id);
    }

    private async Task<HttpResponseMessage> SendAsync(HttpMethod method, string url, string token, object? body = null)
    {
        var request = new HttpRequestMessage(method, url);
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        if (body is not null)
        {
            request.Content = JsonContent.Create(body, options: Json);
        }

        return await _client.SendAsync(request);
    }

    private async Task<T> SendAsync<T>(HttpMethod method, string url, string token, object? body, HttpStatusCode expected)
    {
        var response = await SendAsync(method, url, token, body);
        var text = await response.Content.ReadAsStringAsync();
        Assert.True(expected == response.StatusCode, $"{method} {url}: kutilgan {expected}, keldi {response.StatusCode}: {text}");
        return JsonSerializer.Deserialize<T>(text, Json)!;
    }

    private async Task AssertStatusAsync(HttpStatusCode expected, HttpMethod method, string url, string token, object? body = null)
    {
        var response = await SendAsync(method, url, token, body);
        var text = await response.Content.ReadAsStringAsync();
        Assert.True(expected == response.StatusCode, $"{method} {url}: kutilgan {expected}, keldi {response.StatusCode}: {text}");
    }

    private sealed record Setup(string Teacher, string Student, Guid StudentId, Guid AssignmentId, Guid GroupId);

    /// <summary>O'qituvchi, guruhdagi talaba va e'lon qilingan topshiriq (1 ochiq + 1 yashirin test).</summary>
    private async Task<Setup> SetupAsync(int maxAttempts = 0, bool publish = true, bool addStudentToGroup = true)
    {
        var (teacher, _) = await CreateUserAsync("Teacher");
        var (student, studentId) = await CreateUserAsync("Student");

        var subject = await SendAsync<SubjectDto>(HttpMethod.Post, "/api/v1/subjects", teacher,
            new SaveSubjectRequest("Dasturlash", $"S{Guid.NewGuid():N}"[..12], null, null), HttpStatusCode.Created);
        var group = await SendAsync<GroupDto>(HttpMethod.Post, "/api/v1/groups", teacher,
            new SaveGroupRequest($"G-{Guid.NewGuid():N}"[..14], null, null, null), HttpStatusCode.Created);
        if (addStudentToGroup)
        {
            await SendAsync<GroupDetailsDto>(HttpMethod.Post, $"/api/v1/groups/{group.Id}/members", teacher,
                new AddGroupMembersRequest([studentId]), HttpStatusCode.OK);
        }

        var assignment = await SendAsync<AssignmentDto>(HttpMethod.Post, "/api/v1/assignments", teacher,
            new SaveAssignmentRequest(subject.Id, "Yig'indi", "a+b", ProgrammingLanguage.Python, AssignmentDifficulty.Easy,
                DateTime.UtcNow.AddDays(3), 100, maxAttempts, 2000, 131072, [group.Id]), HttpStatusCode.Created);
        await SendAsync<TestCaseDto>(HttpMethod.Post, $"/api/v1/assignments/{assignment.Id}/test-cases", teacher,
            new SaveTestCaseRequest("1 2", "3", false, 1, null), HttpStatusCode.Created);
        await SendAsync<TestCaseDto>(HttpMethod.Post, $"/api/v1/assignments/{assignment.Id}/test-cases", teacher,
            new SaveTestCaseRequest("SECRET-INPUT", "SECRET-OUTPUT", true, 1, null), HttpStatusCode.Created);
        if (publish)
        {
            await SendAsync<AssignmentDto>(HttpMethod.Post, $"/api/v1/assignments/{assignment.Id}/publish", teacher, null, HttpStatusCode.OK);
        }

        return new Setup(teacher, student, studentId, assignment.Id, group.Id);
    }

    /// <summary>Oldingi yuborishni minimal oraliqdan oldinroq bo'lgandek qiladi (soatni orqaga surib yuboradi).</summary>
    private async Task<SubmissionSummaryDto> SubmitInPastAsync(Setup s, string code = "print(sum(map(int, input().split())))")
    {
        factory.Clock.Offset = -SubmissionRules.MinInterval - TimeSpan.FromSeconds(5);
        try
        {
            return await SendAsync<SubmissionSummaryDto>(HttpMethod.Post, $"/api/v1/student/assignments/{s.AssignmentId}/submissions",
                s.Student, new CreateSubmissionRequest(code), HttpStatusCode.Created);
        }
        finally
        {
            factory.Clock.Offset = TimeSpan.Zero;
        }
    }

    [Fact]
    public async Task Student_SeesPublishedAssignment_WithoutHiddenTests()
    {
        var s = await SetupAsync();

        var list = await SendAsync<List<StudentAssignmentDto>>(HttpMethod.Get, "/api/v1/student/assignments", s.Student, null, HttpStatusCode.OK);
        var item = Assert.Single(list);
        Assert.Equal(s.AssignmentId, item.Id);
        Assert.Equal(0, item.AttemptsUsed);

        var response = await SendAsync(HttpMethod.Get, $"/api/v1/student/assignments/{s.AssignmentId}", s.Student);
        var raw = await response.Content.ReadAsStringAsync();
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.DoesNotContain("SECRET", raw); // yashirin test hech qanday ko'rinishda chiqmaydi

        var details = JsonSerializer.Deserialize<StudentAssignmentDetailsDto>(raw, Json)!;
        Assert.Single(details.SampleTests);
        Assert.Equal(1, details.HiddenTestCount);
        Assert.True(details.CanSubmit);
    }

    [Fact]
    public async Task Student_DoesNotSeeDraft_OrOtherGroupsAssignments()
    {
        var draft = await SetupAsync(publish: false);
        await AssertStatusAsync(HttpStatusCode.NotFound, HttpMethod.Get, $"/api/v1/student/assignments/{draft.AssignmentId}", draft.Student);

        var notMember = await SetupAsync(addStudentToGroup: false);
        var list = await SendAsync<List<StudentAssignmentDto>>(HttpMethod.Get, "/api/v1/student/assignments", notMember.Student, null, HttpStatusCode.OK);
        Assert.Empty(list);
        await AssertStatusAsync(HttpStatusCode.NotFound, HttpMethod.Post, $"/api/v1/student/assignments/{notMember.AssignmentId}/submissions",
            notMember.Student, new CreateSubmissionRequest("print(1)"));
    }

    [Fact]
    public async Task Submit_CreatesPendingAttempt_AndQueuesExecution()
    {
        var s = await SetupAsync();

        var submission = await SubmitInPastAsync(s);
        Assert.Equal(1, submission.AttemptNumber);
        Assert.Equal(SubmissionStatus.Pending, submission.Status);
        Assert.Equal(ProgrammingLanguage.Python, submission.Language);

        // Darhol ikkinchi yuborish: minimal oraliq hali o'tmagan.
        var second = await SendAsync<SubmissionSummaryDto>(HttpMethod.Post, $"/api/v1/student/assignments/{s.AssignmentId}/submissions",
            s.Student, new CreateSubmissionRequest("print(2)"), HttpStatusCode.Created);
        Assert.Equal(2, second.AttemptNumber);
        await AssertStatusAsync(HttpStatusCode.BadRequest, HttpMethod.Post, $"/api/v1/student/assignments/{s.AssignmentId}/submissions",
            s.Student, new CreateSubmissionRequest("print(3)"));

        var mine = await SendAsync<List<SubmissionSummaryDto>>(HttpMethod.Get, $"/api/v1/student/assignments/{s.AssignmentId}/submissions",
            s.Student, null, HttpStatusCode.OK);
        Assert.Equal([2, 1], mine.Select(m => m.AttemptNumber));

        var details = await SendAsync<SubmissionDetailsDto>(HttpMethod.Get, $"/api/v1/submissions/{submission.Id}", s.Student, null, HttpStatusCode.OK);
        Assert.Contains("print(sum", details.SourceCode);

        // O'qituvchi ham ko'radi, boshqa talaba ko'rmaydi.
        var teacherList = await SendAsync<List<TeacherSubmissionDto>>(HttpMethod.Get, $"/api/v1/assignments/{s.AssignmentId}/submissions",
            s.Teacher, null, HttpStatusCode.OK);
        Assert.Equal(2, teacherList.Count);
        var (otherStudent, _) = await CreateUserAsync("Student");
        await AssertStatusAsync(HttpStatusCode.Forbidden, HttpMethod.Get, $"/api/v1/submissions/{submission.Id}", otherStudent);
    }

    [Fact]
    public async Task Submit_RespectsAttemptLimit_AndClosedAssignment()
    {
        var s = await SetupAsync(maxAttempts: 1);
        await SubmitInPastAsync(s);

        await AssertStatusAsync(HttpStatusCode.BadRequest, HttpMethod.Post, $"/api/v1/student/assignments/{s.AssignmentId}/submissions",
            s.Student, new CreateSubmissionRequest("print(1)"));

        var details = await SendAsync<StudentAssignmentDetailsDto>(HttpMethod.Get, $"/api/v1/student/assignments/{s.AssignmentId}", s.Student, null, HttpStatusCode.OK);
        Assert.False(details.CanSubmit);
        Assert.Equal(1, details.Assignment.AttemptsUsed);

        var closed = await SetupAsync();
        await SendAsync<AssignmentDto>(HttpMethod.Post, $"/api/v1/assignments/{closed.AssignmentId}/close", closed.Teacher, null, HttpStatusCode.OK);
        await AssertStatusAsync(HttpStatusCode.BadRequest, HttpMethod.Post, $"/api/v1/student/assignments/{closed.AssignmentId}/submissions",
            closed.Student, new CreateSubmissionRequest("print(1)"));
    }

    [Fact]
    public async Task TestCases_LockedAfterFirstSubmission()
    {
        var s = await SetupAsync();
        await SubmitInPastAsync(s);

        await AssertStatusAsync(HttpStatusCode.Conflict, HttpMethod.Post, $"/api/v1/assignments/{s.AssignmentId}/test-cases", s.Teacher,
            new SaveTestCaseRequest("5 5", "10", false, 1, null));
    }

    [Fact]
    public async Task Teacher_CannotUseStudentEndpoints()
    {
        var (teacher, _) = await CreateUserAsync("Teacher");
        await AssertStatusAsync(HttpStatusCode.Forbidden, HttpMethod.Get, "/api/v1/student/assignments", teacher);
    }
}
