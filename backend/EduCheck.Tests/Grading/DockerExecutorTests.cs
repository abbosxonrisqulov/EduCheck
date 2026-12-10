using System.Text;
using EduCheck.Application.Interfaces.Execution;
using EduCheck.Domain.Enums;
using EduCheck.Infrastructure.ExternalServices.Docker;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;

namespace EduCheck.Tests.Grading;

/// <summary>Docker sandbox bajaruvchisi: natijani talqin qilish va xavfsizlik bayroqlari (Docker'siz).</summary>
public sealed class DockerExecutorTests
{
    private static string B64(string s) => Convert.ToBase64String(Encoding.UTF8.GetBytes(s));

    private static ExecutionOutcome Map(string output, int timeLimitMs = 2000, int memoryLimitKb = 65536) =>
        DockerRunnerResult.Map(DockerRunnerResult.Parse(output)!, timeLimitMs, memoryLimitKb);

    private static string Run(int exit, int cpuMs, int wallMs, int memoryKb, string? stdout = null, string? stderr = null) =>
        $"EDUCHECK-RESULT\nphase=run\nexit={exit}\ncpu_ms={cpuMs}\nwall_ms={wallMs}\nmemory_kb={memoryKb}\n" +
        "time_limit_ms=2000\nwall_limit_ms=5000\n" +
        (stdout is null ? "" : $"stdout={B64(stdout)}\n") +
        (stderr is null ? "" : $"stderr={B64(stderr)}\n");

    [Fact]
    public void Finished_ReturnsOutputTimeAndMemory()
    {
        var outcome = Map(Run(0, 15, 40, 9000, "Salom, dunyo!\n"));
        Assert.Equal(ExecutionOutcomeKind.Finished, outcome.Kind);
        Assert.Equal("Salom, dunyo!\n", outcome.Stdout);
        Assert.Equal(15, outcome.TimeMs);
        Assert.Equal(9000, outcome.MemoryKb);
    }

    [Theory]
    [InlineData(124, 300, 5000, 9000, ExecutionOutcomeKind.TimeLimitExceeded)] // devor vaqti tugadi
    [InlineData(137, 2900, 3000, 9000, ExecutionOutcomeKind.TimeLimitExceeded)] // CPU limiti (SIGKILL)
    [InlineData(0, 2500, 2600, 9000, ExecutionOutcomeKind.TimeLimitExceeded)] // tugadi, lekin limitdan sekin
    [InlineData(137, 100, 200, 60000, ExecutionOutcomeKind.MemoryLimitExceeded)] // OOM
    [InlineData(0, 100, 200, 70000, ExecutionOutcomeKind.MemoryLimitExceeded)] // RSS > limit
    [InlineData(1, 30, 50, 9000, ExecutionOutcomeKind.RuntimeError)]
    [InlineData(139, 30, 50, 9000, ExecutionOutcomeKind.RuntimeError)] // SIGSEGV
    public void Run_IsClassifiedLikeJudge0(int exit, int cpuMs, int wallMs, int memoryKb, ExecutionOutcomeKind expected) =>
        Assert.Equal(expected, Map(Run(exit, cpuMs, wallMs, memoryKb)).Kind);

    [Fact]
    public void RuntimeError_KeepsStderr()
    {
        var outcome = Map(Run(1, 20, 30, 9000, stderr: "ZeroDivisionError: division by zero"));
        Assert.Equal(ExecutionOutcomeKind.RuntimeError, outcome.Kind);
        Assert.Contains("ZeroDivisionError", outcome.Stderr);
    }

    [Fact]
    public void CompileError_ReturnsCompilerOutput()
    {
        var outcome = Map($"some noise\nEDUCHECK-RESULT\nphase=compile\nexit=1\ncompile={B64("main.cpp:1: error: expected ';'")}\n");
        Assert.Equal(ExecutionOutcomeKind.CompilationError, outcome.Kind);
        Assert.Contains("expected ';'", outcome.CompileOutput);
    }

    [Fact]
    public void SetupErrorAndGarbage_AreInternal()
    {
        Assert.Equal(ExecutionOutcomeKind.InternalError, Map($"EDUCHECK-RESULT\nphase=setup\nerror={B64("x")}\n").Kind);
        Assert.Null(DockerRunnerResult.Parse("docker: Error response from daemon"));
    }

    [Theory]
    [InlineData(ProgrammingLanguage.Python, 64)]
    [InlineData(ProgrammingLanguage.Cpp, 768)]
    public void Arguments_IsolateTheContainer(ProgrammingLanguage language, int expectedMemoryMb)
    {
        var args = DockerCodeExecutor.BuildArguments(new DockerExecutorOptions(),
            new ExecutionRequest(language, "x", "", 1000, 1024), "educheck-run-test");
        var joined = string.Join(' ', args);

        Assert.Contains("--network none", joined);
        Assert.Contains("--read-only", joined);
        Assert.Contains("--cap-drop ALL", joined);
        Assert.Contains("--user 65534:65534", joined);
        Assert.Contains("--security-opt no-new-privileges", joined);
        Assert.Contains("--pids-limit 128", joined);
        Assert.Contains($"--memory {expectedMemoryMb + (language == ProgrammingLanguage.Python ? 1 : 0)}m", joined);
        Assert.EndsWith($"educheck-runner:1 educheck-run {DockerCodeExecutor.LanguageName(language)} 1000 1024", joined);
        // Manba kodi argument sifatida emas, stdin orqali beriladi (buyruq qatori limiti va escaping muammosi yo'q).
        Assert.DoesNotContain("x", args.Skip(args.Count - 3));
    }

    [Fact]
    public async Task MissingDockerCli_IsUnavailable_SoTheJobIsRetried()
    {
        var executor = new DockerCodeExecutor(
            Options.Create(new DockerExecutorOptions { DockerPath = "educheck-no-such-docker-binary" }),
            NullLogger<DockerCodeExecutor>.Instance);

        await Assert.ThrowsAsync<CodeExecutorUnavailableException>(() =>
            executor.ExecuteAsync(new ExecutionRequest(ProgrammingLanguage.Python, "print(1)", "", 1000, 65536)));
    }
}
