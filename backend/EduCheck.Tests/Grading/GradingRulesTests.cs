using System.Net;
using System.Text;
using System.Text.Json;
using EduCheck.Application.Grading;
using EduCheck.Application.Interfaces.Execution;
using EduCheck.Domain.Enums;
using EduCheck.Infrastructure.ExternalServices.Judge0;
using Microsoft.Extensions.Options;

namespace EduCheck.Tests.Grading;

/// <summary>Baholash qoidalari (sof funksiyalar) va Judge0 javoblarini talqin qilish.</summary>
public sealed class GradingRulesTests
{
    [Theory]
    [InlineData("5", "5", true)]
    [InlineData("5\n", "5", true)]
    [InlineData("5\r\n", "5\n\n", true)]
    [InlineData("1 2 3", "1 2 3   ", true)]
    [InlineData("a\nb", "a  \r\nb\n", true)]
    [InlineData("1 2 3", "1  2 3", false)]
    [InlineData("Yes", "yes", false)]
    [InlineData("5", "", false)]
    [InlineData("", null, true)]
    public void OutputComparer_IgnoresOnlyTrailingWhitespace(string expected, string? actual, bool equal) =>
        Assert.Equal(equal, OutputComparer.AreEqual(expected, actual));

    [Fact]
    public void ScoreCalculator_IsProportionalToWeights()
    {
        Assert.Equal(75m, ScoreCalculator.Calculate(100, [(1m, true), (2m, true), (1m, false)]));
        Assert.Equal(33.33m, ScoreCalculator.Calculate(100, [(1m, true), (1m, false), (1m, false)]));
        Assert.Equal(0m, ScoreCalculator.Calculate(100, [(1m, false)]));
        Assert.Equal(10m, ScoreCalculator.Calculate(10, [(0.5m, true), (0.5m, true)]));
        Assert.Equal(0m, ScoreCalculator.Calculate(10, []));
    }

    [Theory]
    [InlineData(ExecutionOutcomeKind.Finished, "3\n", TestResultStatus.Passed)]
    [InlineData(ExecutionOutcomeKind.Finished, "4", TestResultStatus.WrongAnswer)]
    [InlineData(ExecutionOutcomeKind.TimeLimitExceeded, null, TestResultStatus.TimeLimitExceeded)]
    [InlineData(ExecutionOutcomeKind.RuntimeError, null, TestResultStatus.RuntimeError)]
    [InlineData(ExecutionOutcomeKind.CompilationError, null, TestResultStatus.CompilationError)]
    [InlineData(ExecutionOutcomeKind.MemoryLimitExceeded, null, TestResultStatus.MemoryLimitExceeded)]
    public void MapStatus_UsesComparerForFinishedPrograms(ExecutionOutcomeKind kind, string? stdout, TestResultStatus expected) =>
        Assert.Equal(expected, GradingService.MapStatus(new ExecutionOutcome(kind, stdout, null, null, 1, 1), "3"));

    // ---------- Judge0 ----------

    private static (Judge0CodeExecutor Executor, StubHandler Handler) CreateJudge0(HttpStatusCode status, object? body)
    {
        var handler = new StubHandler(status, body is null ? "" : JsonSerializer.Serialize(body));
        var http = new HttpClient(handler) { BaseAddress = new Uri("http://judge0.test/") };
        return (new Judge0CodeExecutor(http, Options.Create(new Judge0Options { BaseUrl = "http://judge0.test" })), handler);
    }

    private static string B64(string s) => Convert.ToBase64String(Encoding.UTF8.GetBytes(s));

    private static readonly ExecutionRequest Request = new(ProgrammingLanguage.Python, "print(1)", "2 3", 2000, 131072);

    [Fact]
    public async Task Judge0_Accepted_ReturnsDecodedStdout_AndSendsLimits()
    {
        var (executor, handler) = CreateJudge0(HttpStatusCode.Created,
            new { stdout = B64("5\n"), time = "0.031", memory = 3200, status = new { id = 3, description = "Accepted" } });

        var outcome = await executor.ExecuteAsync(Request);

        Assert.Equal(ExecutionOutcomeKind.Finished, outcome.Kind);
        Assert.Equal("5\n", outcome.Stdout);
        Assert.Equal(31, outcome.TimeMs);
        Assert.Contains("wait=true", handler.LastUrl);
        using var sent = JsonDocument.Parse(handler.LastBody!);
        Assert.Equal(71, sent.RootElement.GetProperty("language_id").GetInt32());
        Assert.Equal(2.0, sent.RootElement.GetProperty("cpu_time_limit").GetDouble());
        Assert.Equal(131072, sent.RootElement.GetProperty("memory_limit").GetInt32());
        Assert.False(sent.RootElement.GetProperty("enable_network").GetBoolean());
        Assert.Equal("print(1)", Encoding.UTF8.GetString(Convert.FromBase64String(sent.RootElement.GetProperty("source_code").GetString()!)));
        Assert.False(sent.RootElement.TryGetProperty("expected_output", out _)); // kutilgan natija sandbox'ga yuborilmaydi
    }

    [Theory]
    [InlineData(5, 1000, ExecutionOutcomeKind.TimeLimitExceeded)]
    [InlineData(6, 1000, ExecutionOutcomeKind.CompilationError)]
    [InlineData(11, 1000, ExecutionOutcomeKind.RuntimeError)]
    [InlineData(11, 131000, ExecutionOutcomeKind.MemoryLimitExceeded)]
    [InlineData(13, 0, ExecutionOutcomeKind.InternalError)]
    public async Task Judge0_StatusMapping(int statusId, int memory, ExecutionOutcomeKind expected)
    {
        var (executor, _) = CreateJudge0(HttpStatusCode.Created, new { memory, status = new { id = statusId, description = "x" } });
        Assert.Equal(expected, (await executor.ExecuteAsync(Request)).Kind);
    }

    [Fact]
    public async Task Judge0_ServerError_IsRetryable()
    {
        var (executor, _) = CreateJudge0(HttpStatusCode.ServiceUnavailable, null);
        await Assert.ThrowsAsync<CodeExecutorUnavailableException>(() => executor.ExecuteAsync(Request));
    }

    private sealed class StubHandler(HttpStatusCode status, string body) : HttpMessageHandler
    {
        public string? LastUrl;
        public string? LastBody;

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            LastUrl = request.RequestUri!.ToString();
            LastBody = request.Content is null ? null : await request.Content.ReadAsStringAsync(cancellationToken);
            return new HttpResponseMessage(status) { Content = new StringContent(body, Encoding.UTF8, "application/json") };
        }
    }
}
