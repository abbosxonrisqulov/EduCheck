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
using EduCheck.Application.Grading;
using EduCheck.Application.Interfaces.Persistence;
using EduCheck.Tests.Auth;
using Microsoft.Extensions.DependencyInjection;

namespace EduCheck.Tests.Teaching;

/// <summary>6-hafta: talaba kabineti va yechim yuborish.</summary>
public sealed partial class StudentSubmissionTests(AuthApiFactory factory) : IClassFixture<AuthApiFactory>
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter() }
    };

    private readonly HttpClient _client = factory.CreateClient();
    private static int _pastSlot;
    private const string HiddenInput = "4000 2345";
    private const string HiddenOutput = "6345";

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
            new SaveTestCaseRequest(HiddenInput, HiddenOutput, true, 1, null), HttpStatusCode.Created);
        if (publish)
        {
            await SendAsync<AssignmentDto>(HttpMethod.Post, $"/api/v1/assignments/{assignment.Id}/publish", teacher, null, HttpStatusCode.OK);
        }

        return new Setup(teacher, student, studentId, assignment.Id, group.Id);
    }

    /// <summary>Oldingi yuborishni minimal oraliqdan oldinroq bo'lgandek qiladi (soatni orqaga surib yuboradi).</summary>
    private async Task<SubmissionSummaryDto> SubmitInPastAsync(Setup s, string code = "print(sum(map(int, input().split())))")
    {
        // Har bir chaqiruv o'tmishdagi navbatdagi "slot"ga tushadi: oldingisidan minimal oraliqdan ko'proq keyin,
        // lekin hozirgi vaqtdan oldin, shuning uchun keyingi oddiy yuborish ham ruxsat etiladi.
        var slot = Interlocked.Increment(ref _pastSlot);
        factory.Clock.Offset = TimeSpan.FromHours(-1) + (SubmissionRules.MinInterval + TimeSpan.FromSeconds(5)) * slot;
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
        Assert.DoesNotContain(HiddenInput, raw); // yashirin test hech qanday ko'rinishda chiqmaydi
        Assert.DoesNotContain(HiddenOutput, raw);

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

    // ---------- 7-hafta: avtomatik baholash ----------

    /// <summary>Fon ishlovchisi o'rniga navbatdagi barcha vazifalarni shu yerda tekshiradi.</summary>
    private async Task ProcessQueueAsync()
    {
        while (true)
        {
            using var scope = factory.Services.CreateScope();
            var jobs = scope.ServiceProvider.GetRequiredService<IExecutionJobRepository>();
            var id = await jobs.ClaimNextAsync(DateTime.UtcNow);
            if (id is null)
            {
                return;
            }

            await scope.ServiceProvider.GetRequiredService<IGradingService>().ProcessAsync(id.Value);
        }
    }

    private Task<SubmissionDetailsDto> GetSubmissionAsync(string token, Guid id) =>
        SendAsync<SubmissionDetailsDto>(HttpMethod.Get, $"/api/v1/submissions/{id}", token, null, HttpStatusCode.OK);

    [Fact]
    public async Task CorrectSolution_GetsFullScore_AndHiddenDataStaysHidden()
    {
        var s = await SetupAsync();
        var submission = await SubmitInPastAsync(s, "sum");
        await ProcessQueueAsync();

        var details = await GetSubmissionAsync(s.Student, submission.Id);
        Assert.Equal(SubmissionStatus.Completed, details.Status);
        Assert.Equal(100m, details.Grade!.FinalScore);
        Assert.Equal(2, details.Grade.PassedTests);
        Assert.All(details.Results, r => Assert.Equal(TestResultStatus.Passed, r.Status));

        var hidden = Assert.Single(details.Results, r => r.IsHidden);
        Assert.Null(hidden.Input);
        Assert.Null(hidden.ExpectedOutput);
        Assert.Null(hidden.ActualOutput);

        // O'qituvchi yashirin test ma'lumotlarini ko'radi.
        var asTeacher = await GetSubmissionAsync(s.Teacher, submission.Id);
        Assert.Equal(HiddenInput, asTeacher.Results.Single(r => r.IsHidden).Input);

        var list = await SendAsync<List<StudentAssignmentDto>>(HttpMethod.Get, "/api/v1/student/assignments", s.Student, null, HttpStatusCode.OK);
        Assert.Equal(100m, list.Single().BestScore);
    }

    [Fact]
    public async Task PartialAndCompileErrors_AreScoredDeterministically()
    {
        var s = await SetupAsync();
        // "wrong" hamma testga 0 chiqaradi: "1 2" → 3 kutiladi, yashirin test ham o'tmaydi.
        var wrong = await SubmitInPastAsync(s, "wrong");
        await ProcessQueueAsync();
        var details = await GetSubmissionAsync(s.Student, wrong.Id);
        Assert.Equal(0m, details.Grade!.AutoScore);
        Assert.All(details.Results, r => Assert.Equal(TestResultStatus.WrongAnswer, r.Status));

        var before = factory.Executor.Calls;
        var compile = await SubmitInPastAsync(s, "compile-error");
        await ProcessQueueAsync();
        details = await GetSubmissionAsync(s.Student, compile.Id);
        Assert.All(details.Results, r => Assert.Equal(TestResultStatus.CompilationError, r.Status));
        Assert.Equal(1, factory.Executor.Calls - before); // kompilyatsiya xatosidan keyin sandbox qayta chaqirilmaydi
        Assert.Contains("SyntaxError", details.Results.First(r => !r.IsHidden).ErrorOutput);
    }

    [Fact]
    public async Task SandboxDown_RetriesThenFails_AndTeacherCanRegrade()
    {
        var s = await SetupAsync();
        await ProcessQueueAsync(); // boshqa testlardan qolgan vazifalar navbatni band qilmasin
        var submission = await SubmitInPastAsync(s, "down");

        for (var i = 0; i < GradingService.MaxRetries; i++)
        {
            using var scope = factory.Services.CreateScope();
            var id = await scope.ServiceProvider.GetRequiredService<IExecutionJobRepository>().ClaimNextAsync(DateTime.UtcNow);
            Assert.NotNull(id);
            await scope.ServiceProvider.GetRequiredService<IGradingService>().ProcessAsync(id.Value);
        }

        var details = await GetSubmissionAsync(s.Student, submission.Id);
        Assert.Equal(SubmissionStatus.Failed, details.Status);
        Assert.Contains("ishlamayapti", details.ErrorMessage);
        Assert.Null(details.Grade);

        var regraded = await SendAsync<SubmissionDetailsDto>(HttpMethod.Post, $"/api/v1/submissions/{submission.Id}/regrade", s.Teacher, null, HttpStatusCode.OK);
        Assert.Equal(SubmissionStatus.Pending, regraded.Status);
        await AssertStatusAsync(HttpStatusCode.Forbidden, HttpMethod.Post, $"/api/v1/submissions/{submission.Id}/regrade", s.Student);
    }

    [Fact]
    public async Task Teacher_OverridesGrade_WithComment()
    {
        var s = await SetupAsync();
        var submission = await SubmitInPastAsync(s, "wrong");
        await ProcessQueueAsync();

        await AssertStatusAsync(HttpStatusCode.BadRequest, HttpMethod.Put, $"/api/v1/submissions/{submission.Id}/grade", s.Teacher,
            new OverrideGradeRequest(150, null));
        var updated = await SendAsync<SubmissionDetailsDto>(HttpMethod.Put, $"/api/v1/submissions/{submission.Id}/grade", s.Teacher,
            new OverrideGradeRequest(40, "Algoritm to'g'ri, chiqish formati xato"), HttpStatusCode.OK);
        Assert.Equal(0m, updated.Grade!.AutoScore);
        Assert.Equal(40m, updated.Grade.FinalScore);

        var asStudent = await GetSubmissionAsync(s.Student, submission.Id);
        Assert.Equal("Algoritm to'g'ri, chiqish formati xato", asStudent.Grade!.TeacherComment);
        await AssertStatusAsync(HttpStatusCode.Forbidden, HttpMethod.Put, $"/api/v1/submissions/{submission.Id}/grade", s.Student,
            new OverrideGradeRequest(100, null));
    }

    [Fact]
    public async Task Run_UsesOnlySampleTests_AndIsNotStored()
    {
        var s = await SetupAsync();

        var results = await SendAsync<List<RunResultDto>>(HttpMethod.Post, $"/api/v1/student/assignments/{s.AssignmentId}/run", s.Student,
            new RunCodeRequest("sum", null), HttpStatusCode.OK);
        var only = Assert.Single(results); // yashirin test ishlatilmaydi
        Assert.Equal(TestResultStatus.Passed, only.Status);
        Assert.Equal("1 2", only.Input);

        var custom = await SendAsync<List<RunResultDto>>(HttpMethod.Post, $"/api/v1/student/assignments/{s.AssignmentId}/run", s.Student,
            new RunCodeRequest("sum", "10 20 30"), HttpStatusCode.OK);
        Assert.Equal("60\n", Assert.Single(custom).Stdout);
        Assert.Null(custom[0].Status);

        var mine = await SendAsync<List<SubmissionSummaryDto>>(HttpMethod.Get, $"/api/v1/student/assignments/{s.AssignmentId}/submissions",
            s.Student, null, HttpStatusCode.OK);
        Assert.Empty(mine);

        await AssertStatusAsync(HttpStatusCode.ServiceUnavailable, HttpMethod.Post, $"/api/v1/student/assignments/{s.AssignmentId}/run", s.Student,
            new RunCodeRequest("down", null));
    }
}
