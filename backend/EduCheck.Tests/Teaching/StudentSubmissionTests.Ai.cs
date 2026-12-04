using System.Net;
using EduCheck.Application.Ai;
using EduCheck.Application.DTOs.Ai;
using EduCheck.Application.DTOs.Submissions;
using EduCheck.Application.Interfaces.Ai;
using EduCheck.Application.Interfaces.Persistence;
using EduCheck.Application.Services;
using EduCheck.Domain.Enums;
using EduCheck.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace EduCheck.Tests.Teaching;

/// <summary>8-hafta: AI tushuntirishlari va fon vazifalari (eslatmalar, bildirishnomalar).</summary>
public sealed partial class StudentSubmissionTests
{
    private void ResetAi()
    {
        factory.Ai.IsEnabled = true;
        factory.Ai.FailNext = 0;
        factory.Ai.Prompts.Clear();
    }

    private async Task<int> ProcessAiQueueAsync()
    {
        var processed = 0;
        while (true)
        {
            using var scope = factory.Services.CreateScope();
            var id = await scope.ServiceProvider.GetRequiredService<IAiFeedbackRepository>().ClaimNextAsync(DateTime.UtcNow);
            if (id is null)
            {
                return processed;
            }

            await scope.ServiceProvider.GetRequiredService<IAiFeedbackProcessor>().ProcessAsync(id.Value);
            processed++;
        }
    }

    private async Task<List<(NotificationType Type, string? Link)>> NotificationsOfAsync(Guid userId)
    {
        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        return (await db.Notifications.Where(n => n.UserId == userId).Select(n => new { n.Type, n.Link }).ToListAsync())
            .Select(n => (n.Type, n.Link)).ToList();
    }

    [Fact]
    public async Task AiFeedback_OnlyAfterGrading_AndNeverSeesHiddenTests()
    {
        ResetAi();
        var s = await SetupAsync();
        // "echo" kirishni stdout va stderr'ga chiqaradi: yashirin test ma'lumoti AI'ga tushmasligi kerak.
        var submission = await SubmitInPastAsync(s, "echo");
        var url = $"/api/v1/submissions/{submission.Id}/ai-feedback";

        var before = await SendAsync<AiFeedbackListDto>(HttpMethod.Get, url, s.Student, null, HttpStatusCode.OK);
        Assert.True(before.Enabled);
        Assert.False(before.CanRequest);
        await AssertStatusAsync(HttpStatusCode.Conflict, HttpMethod.Post, url, s.Student, new RequestAiFeedbackRequest("uz"));

        await ProcessQueueAsync();
        var gradeBefore = (await GetSubmissionAsync(s.Student, submission.Id)).Grade!.FinalScore;

        var queued = await SendAsync<AiFeedbackDto>(HttpMethod.Post, url, s.Student, new RequestAiFeedbackRequest("ru"), HttpStatusCode.Accepted);
        Assert.Equal(AiFeedbackStatus.Pending, queued.Status);
        // Tayyorlanayotgan so'rov bor ekan, yangisi qabul qilinmaydi.
        await AssertStatusAsync(HttpStatusCode.Conflict, HttpMethod.Post, url, s.Student, new RequestAiFeedbackRequest("uz"));

        Assert.Equal(1, await ProcessAiQueueAsync());
        var prompt = Assert.Single(factory.Ai.Prompts);
        var all = prompt.SystemMessage + prompt.UserMessage;
        Assert.DoesNotContain(HiddenInput, all);
        Assert.DoesNotContain(HiddenOutput, all);
        Assert.Contains("1 2", prompt.UserMessage);          // ochiq test ko'rsatiladi
        Assert.Contains("echo", prompt.UserMessage);         // talaba kodi
        Assert.Contains("(hidden): RuntimeError", prompt.UserMessage);
        Assert.Contains("русский", prompt.SystemMessage);

        var after = await SendAsync<AiFeedbackListDto>(HttpMethod.Get, url, s.Student, null, HttpStatusCode.OK);
        var item = Assert.Single(after.Items);
        Assert.Equal(AiFeedbackStatus.Ready, item.Status);
        Assert.Equal("Kod ikkinchi sonni qo'shmayapti.", item.Explanation);
        Assert.Equal(2, item.Suggestions.Count);
        Assert.Equal("ru", item.Language);

        // AI bahoga ta'sir qilmaydi, talabaga bildirishnoma keladi.
        Assert.Equal(gradeBefore, (await GetSubmissionAsync(s.Student, submission.Id)).Grade!.FinalScore);
        Assert.Contains(await NotificationsOfAsync(s.StudentId), n => n.Type == NotificationType.FeedbackReady);
    }

    [Fact]
    public async Task AiFeedback_RespectsAccessAndLimits()
    {
        ResetAi();
        var s = await SetupAsync();
        var submission = await SubmitInPastAsync(s, "wrong");
        await ProcessQueueAsync();
        var url = $"/api/v1/submissions/{submission.Id}/ai-feedback";

        var (other, _) = await CreateUserAsync("Student");
        await AssertStatusAsync(HttpStatusCode.Forbidden, HttpMethod.Get, url, other);
        await AssertStatusAsync(HttpStatusCode.Forbidden, HttpMethod.Post, url, other, new RequestAiFeedbackRequest("uz"));
        await AssertStatusAsync(HttpStatusCode.BadRequest, HttpMethod.Post, url, s.Student, new RequestAiFeedbackRequest("de"));

        // Testlarda urinish uchun limit 2 ta.
        for (var i = 0; i < 2; i++)
        {
            await SendAsync<AiFeedbackDto>(HttpMethod.Post, url, s.Student, new RequestAiFeedbackRequest("uz"), HttpStatusCode.Accepted);
            await ProcessAiQueueAsync();
        }

        var list = await SendAsync<AiFeedbackListDto>(HttpMethod.Get, url, s.Student, null, HttpStatusCode.OK);
        Assert.False(list.CanRequest);
        Assert.Contains("limit", list.CannotRequestReason);
        await AssertStatusAsync(HttpStatusCode.Conflict, HttpMethod.Post, url, s.Student, new RequestAiFeedbackRequest("uz"));

        // Fan o'qituvchisi tushuntirishlarni ko'radi.
        var asTeacher = await SendAsync<AiFeedbackListDto>(HttpMethod.Get, url, s.Teacher, null, HttpStatusCode.OK);
        Assert.Equal(2, asTeacher.Items.Count);
    }

    [Fact]
    public async Task AiFeedback_ProviderDown_RetriesThenFails_AndDisabledReturns503()
    {
        ResetAi();
        var s = await SetupAsync();
        var submission = await SubmitInPastAsync(s, "wrong");
        await ProcessQueueAsync();
        var url = $"/api/v1/submissions/{submission.Id}/ai-feedback";

        factory.Ai.FailNext = AiFeedbackOptionsDefaults.MaxRetries;
        await SendAsync<AiFeedbackDto>(HttpMethod.Post, url, s.Student, new RequestAiFeedbackRequest("en"), HttpStatusCode.Accepted);
        Assert.Equal(AiFeedbackOptionsDefaults.MaxRetries, await ProcessAiQueueAsync());

        var list = await SendAsync<AiFeedbackListDto>(HttpMethod.Get, url, s.Student, null, HttpStatusCode.OK);
        var failed = Assert.Single(list.Items);
        Assert.Equal(AiFeedbackStatus.Failed, failed.Status);
        Assert.NotNull(failed.ErrorMessage);
        Assert.True(list.CanRequest); // muvaffaqiyatsiz so'rov urinish limitiga kirmaydi

        factory.Ai.IsEnabled = false;
        try
        {
            var disabled = await SendAsync<AiFeedbackListDto>(HttpMethod.Get, url, s.Student, null, HttpStatusCode.OK);
            Assert.False(disabled.Enabled);
            await AssertStatusAsync(HttpStatusCode.ServiceUnavailable, HttpMethod.Post, url, s.Student, new RequestAiFeedbackRequest("uz"));
        }
        finally
        {
            factory.Ai.IsEnabled = true;
        }
    }

    [Fact]
    public async Task Publish_NotifiesStudents_AndDeadlineReminderIsSentOnce()
    {
        var s = await SetupAsync();
        Assert.Contains(await NotificationsOfAsync(s.StudentId), n => n.Type == NotificationType.AssignmentPublished);

        var submitted = await SetupAsync();
        await SubmitInPastAsync(submitted, "sum");
        await ProcessQueueAsync();

        // Muddatgacha 24 soatdan kam qolgan payt.
        factory.Clock.Offset = TimeSpan.FromDays(2.5);
        try
        {
            for (var i = 0; i < 2; i++)
            {
                using var scope = factory.Services.CreateScope();
                await scope.ServiceProvider.GetRequiredService<IDeadlineReminderService>().SendDueRemindersAsync();
            }
        }
        finally
        {
            factory.Clock.Offset = TimeSpan.Zero;
        }

        var reminders = (await NotificationsOfAsync(s.StudentId)).Where(n => n.Type == NotificationType.DeadlineReminder).ToList();
        var reminder = Assert.Single(reminders);
        Assert.Equal($"/student/assignments/{s.AssignmentId}", reminder.Link);
        Assert.DoesNotContain(await NotificationsOfAsync(submitted.StudentId), n => n.Type == NotificationType.DeadlineReminder);
    }

    [Fact]
    public void PromptBuilder_StripsHiddenData_AndParserHandlesPlainText()
    {
        var context = new AiFeedbackContext("T", "D", ProgrammingLanguage.Python, "code", "uz",
        [
            new AiTestFinding(1, false, TestResultStatus.WrongAnswer, "1 2", "3", "0", null),
            new AiTestFinding(2, true, TestResultStatus.WrongAnswer, "SECRET-IN", "SECRET-OUT", "SECRET-ACT", "SECRET-ERR")
        ]);
        var prompt = AiPromptBuilder.Build(context, 500);
        Assert.DoesNotContain("SECRET", prompt.UserMessage);
        Assert.Contains("Test #2 (hidden): WrongAnswer", prompt.UserMessage);
        Assert.Contains("Do NOT write a complete corrected solution", prompt.SystemMessage);

        Assert.Equal(("Oddiy matn", null), AiPromptBuilder.Parse("Oddiy matn"));
        var (explanation, suggestions) = AiPromptBuilder.Parse("```json\n{\"explanation\":\"E\",\"suggestions\":[\"a\",\"b\"]}\n```");
        Assert.Equal("E", explanation);
        Assert.Equal("a\nb", suggestions);
    }

    private static class AiFeedbackOptionsDefaults
    {
        public static readonly int MaxRetries = new AiFeedbackOptions().MaxRetries;
    }
}
