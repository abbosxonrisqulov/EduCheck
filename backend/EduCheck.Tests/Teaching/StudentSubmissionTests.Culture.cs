using System.Globalization;
using System.Text.Json;
using System.Net;
using EduCheck.Application.DTOs.Assignments;
using EduCheck.Domain.Enums;
using EduCheck.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace EduCheck.Tests.Teaching;

public sealed partial class StudentSubmissionTests
{
    /// <summary>
    /// Windows'da tizim tili o'zbekcha bo'lsa o'nli kasr vergul bilan yoziladi ("12,5"). Audit logidagi JSON (jsonb)
    /// bundan buzilmasligi kerak: aks holda PostgreSQL natijani saqlamaydi va urinish "Tekshirilmoqda" da qotadi.
    /// </summary>
    [Fact]
    public async Task Grading_WritesValidJson_UnderCommaDecimalCulture()
    {
        var original = CultureInfo.CurrentCulture;
        CultureInfo.CurrentCulture = new CultureInfo("uz-Latn-UZ");
        try
        {
            Assert.Equal(",", CultureInfo.CurrentCulture.NumberFormat.NumberDecimalSeparator);
            var s = await SetupAsync();
            // Uchinchi test ataylab noto'g'ri kutilgan natija bilan: 3 tadan 2 tasi o'tadi → kasr ball (66.67).
            await SendAsync<TestCaseDto>(HttpMethod.Post, $"/api/v1/assignments/{s.AssignmentId}/test-cases", s.Teacher,
                new SaveTestCaseRequest("5 5", "11", true, 1, null), HttpStatusCode.Created);
            var submission = await SubmitInPastAsync(s, "sum");
            await ProcessQueueAsync();
            Assert.Equal(SubmissionStatus.Completed, (await GetSubmissionAsync(s.Student, submission.Id)).Status);

            using var scope = factory.Services.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
            var details = await db.ActivityLogs.Where(l => l.EntityId == submission.Id && l.Details != null)
                .Select(l => l.Details!).ToListAsync();
            Assert.NotEmpty(details);
            foreach (var json in details)
            {
                using var _ = JsonDocument.Parse(json); // buzilgan JSON bo'lsa JsonException
            }

            Assert.Contains(details, d => d.Contains("\"score\":66.67"));
        }
        finally
        {
            CultureInfo.CurrentCulture = original;
        }
    }

    [Fact]
    public async Task UnexpectedError_DoesNotLeaveJobRunning()
    {
        var s = await SetupAsync();
        var submission = await SubmitInPastAsync(s, "crash");
        var worker = ActivatorUtilities.CreateInstance<EduCheck.Infrastructure.BackgroundJobs.ExecutionWorker>(factory.Services);

        Assert.Equal(EduCheck.Application.Grading.GradingOutcome.WillRetry, await worker.ProcessNextAsync(CancellationToken.None));

        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var job = await db.ExecutionJobs.AsNoTracking().SingleAsync(j => j.SubmissionId == submission.Id);
        Assert.Equal(ExecutionJobStatus.Queued, job.Status);
        Assert.Equal(1, job.RetryCount);
        Assert.Contains("kutilmagan", job.ErrorMessage);
        Assert.Equal(SubmissionStatus.Pending, (await GetSubmissionAsync(s.Student, submission.Id)).Status);

        // Umumiy fixture: boshqa testlarning navbatiga xalaqit bermasin.
        var tracked = await db.ExecutionJobs.SingleAsync(j => j.Id == job.Id);
        tracked.Status = ExecutionJobStatus.Cancelled;
        await db.SaveChangesAsync();
    }
}
