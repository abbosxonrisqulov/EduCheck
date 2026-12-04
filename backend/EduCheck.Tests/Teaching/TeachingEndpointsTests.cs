using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using EduCheck.Application.DTOs.Assignments;
using EduCheck.Application.DTOs.Auth;
using EduCheck.Application.DTOs.Groups;
using EduCheck.Application.DTOs.Subjects;
using EduCheck.Application.DTOs.Users;
using EduCheck.Domain.Enums;
using EduCheck.Tests.Auth;

namespace EduCheck.Tests.Teaching;

/// <summary>5-hafta: fanlar, guruhlar, topshiriqlar va test holatlari API (ruxsatlar bilan).</summary>
public sealed class TeachingEndpointsTests(AuthApiFactory factory) : IClassFixture<AuthApiFactory>
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter() }
    };

    private readonly HttpClient _client = factory.CreateClient();

    // ---------- yordamchilar ----------

    private static string Unique(string prefix) => $"{prefix}-{Guid.NewGuid():N}"[..20];

    private async Task<string> LoginAsync(string email, string password)
    {
        var response = await _client.PostAsJsonAsync("/api/v1/auth/login", new LoginRequest(email, password));
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        return (await response.Content.ReadFromJsonAsync<AuthResponse>(Json))!.AccessToken;
    }

    private Task<string> AdminAsync() => LoginAsync(AuthApiFactory.AdminEmail, AuthApiFactory.AdminPassword);

    private async Task<(string Token, Guid Id)> CreateUserAsync(string role)
    {
        var admin = await AdminAsync();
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

    private Task<SubjectDto> CreateSubjectAsync(string token, Guid? teacherId = null) =>
        SendAsync<SubjectDto>(HttpMethod.Post, "/api/v1/subjects", token,
            new SaveSubjectRequest("Dasturlash asoslari", Unique("CS"), "Python asoslari", teacherId), HttpStatusCode.Created);

    private Task<GroupDto> CreateGroupAsync(string token) =>
        SendAsync<GroupDto>(HttpMethod.Post, "/api/v1/groups", token,
            new SaveGroupRequest(Unique("IT"), null, 2026, null), HttpStatusCode.Created);

    private static SaveAssignmentRequest AssignmentRequest(Guid subjectId, IReadOnlyList<Guid>? groupIds = null, DateTime? due = null) => new(
        subjectId, "Ikki son yig'indisi", "a va b ni o'qib, a+b ni chiqaring.",
        ProgrammingLanguage.Python, AssignmentDifficulty.Easy,
        due ?? DateTime.UtcNow.AddDays(7), 100, 0, 2000, 131072, groupIds);

    private Task<AssignmentDto> CreateAssignmentAsync(string token, Guid subjectId, IReadOnlyList<Guid>? groupIds = null) =>
        SendAsync<AssignmentDto>(HttpMethod.Post, "/api/v1/assignments", token,
            AssignmentRequest(subjectId, groupIds), HttpStatusCode.Created);

    private Task<TestCaseDto> AddTestAsync(string token, Guid assignmentId, bool hidden) =>
        SendAsync<TestCaseDto>(HttpMethod.Post, $"/api/v1/assignments/{assignmentId}/test-cases", token,
            new SaveTestCaseRequest("2 3\r\n", "5\r\n", hidden, 1, null), HttpStatusCode.Created);

    // ---------- fanlar ----------

    [Fact]
    public async Task Teacher_CreatesSubject_AndSeesOnlyOwnSubjects()
    {
        var (teacherA, teacherAId) = await CreateUserAsync("Teacher");
        var (teacherB, _) = await CreateUserAsync("Teacher");

        var subject = await CreateSubjectAsync(teacherA);
        Assert.Equal(teacherAId, subject.TeacherId);
        Assert.Equal(subject.Code.ToUpperInvariant(), subject.Code);

        var listA = await SendAsync<List<SubjectDto>>(HttpMethod.Get, "/api/v1/subjects", teacherA, null, HttpStatusCode.OK);
        var listB = await SendAsync<List<SubjectDto>>(HttpMethod.Get, "/api/v1/subjects", teacherB, null, HttpStatusCode.OK);
        Assert.Contains(listA, s => s.Id == subject.Id);
        Assert.DoesNotContain(listB, s => s.Id == subject.Id);

        // Boshqa o'qituvchi o'zgartira olmaydi.
        await AssertStatusAsync(HttpStatusCode.Forbidden, HttpMethod.Put, $"/api/v1/subjects/{subject.Id}", teacherB,
            new SaveSubjectRequest("Buzish", subject.Code, null, null));
        await AssertStatusAsync(HttpStatusCode.Forbidden, HttpMethod.Delete, $"/api/v1/subjects/{subject.Id}", teacherB);
    }

    [Fact]
    public async Task Student_CannotAccessTeacherEndpoints()
    {
        var (student, _) = await CreateUserAsync("Student");

        await AssertStatusAsync(HttpStatusCode.Forbidden, HttpMethod.Get, "/api/v1/subjects", student);
        await AssertStatusAsync(HttpStatusCode.Forbidden, HttpMethod.Get, "/api/v1/groups", student);
        await AssertStatusAsync(HttpStatusCode.Forbidden, HttpMethod.Get, "/api/v1/assignments", student);
        await AssertStatusAsync(HttpStatusCode.Forbidden, HttpMethod.Get, "/api/v1/users/students", student);
    }

    [Fact]
    public async Task Subject_DuplicateCode_Returns409()
    {
        var (teacher, _) = await CreateUserAsync("Teacher");
        var subject = await CreateSubjectAsync(teacher);

        await AssertStatusAsync(HttpStatusCode.Conflict, HttpMethod.Post, "/api/v1/subjects", teacher,
            new SaveSubjectRequest("Boshqa fan", subject.Code.ToLowerInvariant(), null, null));
    }

    [Fact]
    public async Task Admin_MustChooseTeacher_WhenCreatingSubject()
    {
        var admin = await AdminAsync();
        var (_, teacherId) = await CreateUserAsync("Teacher");
        var (_, studentId) = await CreateUserAsync("Student");

        await AssertStatusAsync(HttpStatusCode.BadRequest, HttpMethod.Post, "/api/v1/subjects", admin,
            new SaveSubjectRequest("Fan", Unique("AD"), null, null));
        await AssertStatusAsync(HttpStatusCode.BadRequest, HttpMethod.Post, "/api/v1/subjects", admin,
            new SaveSubjectRequest("Fan", Unique("AD"), null, studentId));

        var subject = await CreateSubjectAsync(admin, teacherId);
        Assert.Equal(teacherId, subject.TeacherId);
    }

    // ---------- guruhlar ----------

    [Fact]
    public async Task Curator_ManagesMembers_OnlyStudentsAllowed()
    {
        var (teacher, teacherId) = await CreateUserAsync("Teacher");
        var (otherTeacher, otherTeacherId) = await CreateUserAsync("Teacher");
        var (_, studentId) = await CreateUserAsync("Student");

        var group = await CreateGroupAsync(teacher);
        Assert.Equal(teacherId, group.CuratorId);

        var details = await SendAsync<GroupDetailsDto>(HttpMethod.Post, $"/api/v1/groups/{group.Id}/members", teacher,
            new AddGroupMembersRequest([studentId, studentId]), HttpStatusCode.OK);
        Assert.Single(details.Members);
        Assert.Equal(1, details.Group.MemberCount);

        // Takroran qo'shish xato emas, a'zo ikki marta yozilmaydi.
        details = await SendAsync<GroupDetailsDto>(HttpMethod.Post, $"/api/v1/groups/{group.Id}/members", teacher,
            new AddGroupMembersRequest([studentId]), HttpStatusCode.OK);
        Assert.Single(details.Members);

        // O'qituvchini talaba sifatida qo'shib bo'lmaydi.
        await AssertStatusAsync(HttpStatusCode.BadRequest, HttpMethod.Post, $"/api/v1/groups/{group.Id}/members", teacher,
            new AddGroupMembersRequest([otherTeacherId]));

        // Kurator bo'lmagan o'qituvchi ko'radi, lekin o'zgartira olmaydi.
        await AssertStatusAsync(HttpStatusCode.OK, HttpMethod.Get, $"/api/v1/groups/{group.Id}", otherTeacher);
        await AssertStatusAsync(HttpStatusCode.Forbidden, HttpMethod.Delete, $"/api/v1/groups/{group.Id}/members/{studentId}", otherTeacher);

        await AssertStatusAsync(HttpStatusCode.NoContent, HttpMethod.Delete, $"/api/v1/groups/{group.Id}/members/{studentId}", teacher);
        details = await SendAsync<GroupDetailsDto>(HttpMethod.Get, $"/api/v1/groups/{group.Id}", teacher, null, HttpStatusCode.OK);
        Assert.Empty(details.Members);
    }

    [Fact]
    public async Task Teacher_CanSearchStudents()
    {
        var (teacher, _) = await CreateUserAsync("Teacher");
        var (_, studentId) = await CreateUserAsync("Student");

        var found = await SendAsync<List<UserSummaryDto>>(HttpMethod.Get, "/api/v1/users/students?search=student-&limit=100", teacher, null, HttpStatusCode.OK);
        Assert.Contains(found, s => s.Id == studentId);
    }

    // ---------- topshiriqlar va testlar ----------

    [Fact]
    public async Task Assignment_FullLifecycle()
    {
        var (teacher, _) = await CreateUserAsync("Teacher");
        var subject = await CreateSubjectAsync(teacher);
        var group = await CreateGroupAsync(teacher);

        var assignment = await CreateAssignmentAsync(teacher, subject.Id);
        Assert.Equal(AssignmentStatus.Draft, assignment.Status);
        Assert.Equal(AssignmentDifficulty.Easy, assignment.Difficulty);

        // Test va guruh yo'q: e'lon qilib bo'lmaydi.
        await AssertStatusAsync(HttpStatusCode.BadRequest, HttpMethod.Post, $"/api/v1/assignments/{assignment.Id}/publish", teacher);

        // Faqat yashirin test: hali ham bo'lmaydi (talabaga namunaviy test kerak).
        var hidden = await AddTestAsync(teacher, assignment.Id, hidden: true);
        Assert.Equal("2 3\n", hidden.Input); // \r\n normallashtirildi
        Assert.Equal(1, hidden.OrderIndex);
        var open = await AddTestAsync(teacher, assignment.Id, hidden: false);
        Assert.Equal(2, open.OrderIndex);

        // Guruh hali biriktirilmagan.
        await AssertStatusAsync(HttpStatusCode.BadRequest, HttpMethod.Post, $"/api/v1/assignments/{assignment.Id}/publish", teacher);

        assignment = await SendAsync<AssignmentDto>(HttpMethod.Put, $"/api/v1/assignments/{assignment.Id}", teacher,
            AssignmentRequest(subject.Id, [group.Id]), HttpStatusCode.OK);
        Assert.Single(assignment.Groups);
        Assert.Equal(2, assignment.TestCaseCount);
        Assert.Equal(1, assignment.HiddenTestCaseCount);

        assignment = await SendAsync<AssignmentDto>(HttpMethod.Post, $"/api/v1/assignments/{assignment.Id}/publish", teacher, null, HttpStatusCode.OK);
        Assert.Equal(AssignmentStatus.Published, assignment.Status);
        Assert.NotNull(assignment.PublishedAtUtc);

        // E'lon qilinganini o'chirib bo'lmaydi, faqat yopiladi.
        await AssertStatusAsync(HttpStatusCode.Conflict, HttpMethod.Delete, $"/api/v1/assignments/{assignment.Id}", teacher);
        // Ikkala test ham turibdi; bittasini o'chirish mumkin, oxirgisini emas.
        await AssertStatusAsync(HttpStatusCode.NoContent, HttpMethod.Delete, $"/api/v1/assignments/{assignment.Id}/test-cases/{hidden.Id}", teacher);
        await AssertStatusAsync(HttpStatusCode.Conflict, HttpMethod.Delete, $"/api/v1/assignments/{assignment.Id}/test-cases/{open.Id}", teacher);

        assignment = await SendAsync<AssignmentDto>(HttpMethod.Post, $"/api/v1/assignments/{assignment.Id}/close", teacher, null, HttpStatusCode.OK);
        Assert.Equal(AssignmentStatus.Closed, assignment.Status);
        await AssertStatusAsync(HttpStatusCode.Conflict, HttpMethod.Post, $"/api/v1/assignments/{assignment.Id}/test-cases", teacher,
            new SaveTestCaseRequest("1", "1", false, 1, null));

        assignment = await SendAsync<AssignmentDto>(HttpMethod.Post, $"/api/v1/assignments/{assignment.Id}/reopen", teacher, null, HttpStatusCode.OK);
        Assert.Equal(AssignmentStatus.Published, assignment.Status);
    }

    [Fact]
    public async Task Assignment_PastDueDate_Returns400()
    {
        var (teacher, _) = await CreateUserAsync("Teacher");
        var subject = await CreateSubjectAsync(teacher);

        await AssertStatusAsync(HttpStatusCode.BadRequest, HttpMethod.Post, "/api/v1/assignments", teacher,
            AssignmentRequest(subject.Id, due: DateTime.UtcNow.AddMinutes(-1)));
    }

    [Fact]
    public async Task OtherTeacher_CannotSeeOrEditAssignmentOrTests()
    {
        var (teacher, _) = await CreateUserAsync("Teacher");
        var (other, _) = await CreateUserAsync("Teacher");
        var subject = await CreateSubjectAsync(teacher);
        var assignment = await CreateAssignmentAsync(teacher, subject.Id);
        await AddTestAsync(teacher, assignment.Id, hidden: true);

        // Yashirin testlar begona o'qituvchiga ham ko'rinmaydi.
        await AssertStatusAsync(HttpStatusCode.Forbidden, HttpMethod.Get, $"/api/v1/assignments/{assignment.Id}", other);
        await AssertStatusAsync(HttpStatusCode.Forbidden, HttpMethod.Get, $"/api/v1/assignments/{assignment.Id}/test-cases", other);
        await AssertStatusAsync(HttpStatusCode.Forbidden, HttpMethod.Post, $"/api/v1/assignments/{assignment.Id}/test-cases", other,
            new SaveTestCaseRequest("1", "1", false, 1, null));
        // Begona fanga topshiriq ham yaratib bo'lmaydi.
        await AssertStatusAsync(HttpStatusCode.Forbidden, HttpMethod.Post, "/api/v1/assignments", other, AssignmentRequest(subject.Id));

        var list = await SendAsync<List<AssignmentDto>>(HttpMethod.Get, "/api/v1/assignments", other, null, HttpStatusCode.OK);
        Assert.DoesNotContain(list, a => a.Id == assignment.Id);

        // Admin hammasini ko'radi.
        var admin = await AdminAsync();
        var tests = await SendAsync<List<TestCaseDto>>(HttpMethod.Get, $"/api/v1/assignments/{assignment.Id}/test-cases", admin, null, HttpStatusCode.OK);
        Assert.Single(tests);
    }

    [Fact]
    public async Task Subject_WithAssignments_CannotBeDeleted()
    {
        var (teacher, _) = await CreateUserAsync("Teacher");
        var subject = await CreateSubjectAsync(teacher);
        var assignment = await CreateAssignmentAsync(teacher, subject.Id);

        await AssertStatusAsync(HttpStatusCode.Conflict, HttpMethod.Delete, $"/api/v1/subjects/{subject.Id}", teacher);
        await AssertStatusAsync(HttpStatusCode.NoContent, HttpMethod.Delete, $"/api/v1/assignments/{assignment.Id}", teacher);
        await AssertStatusAsync(HttpStatusCode.NoContent, HttpMethod.Delete, $"/api/v1/subjects/{subject.Id}", teacher);
    }

    // ---------- administrator ----------

    [Fact]
    public async Task Admin_DeactivatesUser_WhoThenCannotLogIn()
    {
        var admin = await AdminAsync();
        var email = $"blocked-{Guid.NewGuid():N}@test.local";
        var user = await SendAsync<UserDto>(HttpMethod.Post, "/api/v1/users", admin,
            new { email, password = "Password123", firstName = "A", lastName = "B", role = "Student" }, HttpStatusCode.Created);

        var updated = await SendAsync<UserDto>(HttpMethod.Put, $"/api/v1/users/{user.Id}/status", admin,
            new ChangeStatusRequest(false), HttpStatusCode.OK);
        Assert.False(updated.IsActive);

        var login = await _client.PostAsJsonAsync("/api/v1/auth/login", new LoginRequest(email, "Password123"));
        Assert.NotEqual(HttpStatusCode.OK, login.StatusCode);

        var filtered = await SendAsync<PagedResult<UserDto>>(HttpMethod.Get, $"/api/v1/users?search={email}&isActive=false", admin, null, HttpStatusCode.OK);
        Assert.Single(filtered.Items);
    }
}
