using System.ComponentModel;
using System.Diagnostics;
using System.Globalization;
using System.Text;
using EduCheck.Application.Interfaces.Execution;
using EduCheck.Domain.Enums;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace EduCheck.Infrastructure.ExternalServices.Docker;

/// <summary>
/// Judge0 o'rniga development uchun kod bajaruvchi: har bir bajarish alohida, bir martalik Docker konteynerida.
/// Konteyner: tarmoqsiz, root'siz (nobody), barcha capability'larsiz, faqat o'qiladigan fayl tizimi,
/// xotira/CPU/jarayon limitlari bilan. Vaqt va xotira o'lchovi konteyner ichida (GNU time) qilinadi.
/// Judge0 cgroup v1 talab qiladi, bu esa yangi Docker Desktop (WSL2) da mavjud emas: shu sabab bu variant bor.
/// Talaba kodi API jarayonida bajarilmaydi: API faqat <c>docker run</c> ni chaqiradi.
/// </summary>
public sealed class DockerCodeExecutor(IOptions<DockerExecutorOptions> options, ILogger<DockerCodeExecutor> logger) : ICodeExecutor
{
    private static readonly UTF8Encoding Utf8 = new(encoderShouldEmitUTF8Identifier: false);

    public static string? LanguageName(ProgrammingLanguage language) => language switch
    {
        ProgrammingLanguage.Python => "python",
        ProgrammingLanguage.JavaScript => "javascript",
        ProgrammingLanguage.Cpp => "cpp",
        ProgrammingLanguage.Java => "java",
        ProgrammingLanguage.CSharp => "csharp",
        ProgrammingLanguage.Pascal => "pascal",
        _ => null
    };

    public static bool IsCompiled(ProgrammingLanguage language) =>
        language is ProgrammingLanguage.Cpp or ProgrammingLanguage.Java or ProgrammingLanguage.CSharp or ProgrammingLanguage.Pascal;

    /// <summary><c>docker run</c> argumentlari (testlarda tekshiriladi).</summary>
    public static IReadOnlyList<string> BuildArguments(DockerExecutorOptions settings, ExecutionRequest request, string containerName)
    {
        var language = LanguageName(request.Language) ?? throw new ArgumentOutOfRangeException(nameof(request));

        // Konteyner limiti: dastur limiti + skript/o'lchov uchun zaxira; kompilyator uchun kamida CompileMemoryMb.
        // Aniq xotira limiti natijada (maksimal RSS > limit → MLE) tekshiriladi.
        var memoryMb = (int)Math.Ceiling(request.MemoryLimitKb / 1024.0) + 64;
        if (IsCompiled(request.Language))
        {
            memoryMb = Math.Max(memoryMb, settings.CompileMemoryMb);
        }

        return
        [
            "run", "--rm", "-i",
            "--name", containerName,
            "--network", "none",
            "--read-only",
            "--tmpfs", "/box:rw,exec,nosuid,size=64m,mode=1777",
            "--tmpfs", "/tmp:rw,exec,nosuid,size=64m,mode=1777",
            "--user", "65534:65534",
            "--cap-drop", "ALL",
            "--security-opt", "no-new-privileges",
            "--memory", $"{memoryMb}m",
            "--memory-swap", $"{memoryMb}m",
            "--cpus", settings.Cpus.ToString("0.##", CultureInfo.InvariantCulture),
            "--pids-limit", settings.PidsLimit.ToString(CultureInfo.InvariantCulture),
            "--ulimit", "nofile=256:256",
            "--log-driver", "none",
            settings.Image,
            "educheck-run", language,
            request.TimeLimitMs.ToString(CultureInfo.InvariantCulture),
            request.MemoryLimitKb.ToString(CultureInfo.InvariantCulture)
        ];
    }

    public async Task<ExecutionOutcome> ExecuteAsync(ExecutionRequest request, CancellationToken ct = default)
    {
        var settings = options.Value;
        if (LanguageName(request.Language) is null)
        {
            return new ExecutionOutcome(ExecutionOutcomeKind.InternalError, null, $"Til sozlanmagan: {request.Language}", null, null, null);
        }

        var startedAt = DateTime.UtcNow;
        var containerName = "educheck-run-" + Guid.NewGuid().ToString("N");
        logger.LogInformation("Docker sandbox: {Language} kodi bajarilmoqda ({Container})", request.Language, containerName);
        var psi = new ProcessStartInfo(settings.DockerPath)
        {
            RedirectStandardInput = true,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            UseShellExecute = false,
            CreateNoWindow = true,
            StandardInputEncoding = Utf8,
            StandardOutputEncoding = Utf8,
            StandardErrorEncoding = Utf8
        };
        foreach (var arg in BuildArguments(settings, request, containerName))
        {
            psi.ArgumentList.Add(arg);
        }

        using var process = new Process { StartInfo = psi };
        try
        {
            process.Start();
        }
        catch (Exception ex) when (ex is Win32Exception or InvalidOperationException)
        {
            throw new CodeExecutorUnavailableException(
                $"docker ishga tushmadi ({settings.DockerPath}): {ex.Message}. Docker Desktop ishlayotganini tekshiring.", ex);
        }

        // Kompilyatsiya (30 s gacha) + devor vaqti limiti + konteyner ishga tushishi.
        var wallLimitMs = request.TimeLimitMs * 2 + 1000;
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(ct);
        timeout.CancelAfter(TimeSpan.FromMilliseconds(wallLimitMs) + TimeSpan.FromSeconds(30 + settings.OverheadTimeoutSeconds));

        var stdoutTask = process.StandardOutput.ReadToEndAsync(timeout.Token);
        var stderrTask = process.StandardError.ReadToEndAsync(timeout.Token);
        try
        {
            try
            {
                // 1-qator: manba kodi (base64), keyin dastur kirishi.
                await process.StandardInput.WriteAsync(Convert.ToBase64String(Utf8.GetBytes(request.SourceCode)).AsMemory(), timeout.Token);
                await process.StandardInput.WriteAsync("\n".AsMemory(), timeout.Token);
                await process.StandardInput.WriteAsync(request.Stdin.AsMemory(), timeout.Token);
                process.StandardInput.Close();
            }
            catch (IOException)
            {
                // docker erta tugadi (masalan, image yo'q): sababi stderr'da, quyida o'qiladi.
            }

            await process.WaitForExitAsync(timeout.Token);
        }
        catch (OperationCanceledException ex)
        {
            await KillAsync(process, settings, containerName);
            if (ct.IsCancellationRequested)
            {
                throw;
            }

            throw new CodeExecutorUnavailableException("Docker sandbox javob bermadi (vaqt tugadi).", ex);
        }

        string stdout, stderr;
        try
        {
            stdout = await stdoutTask;
            stderr = await stderrTask;
        }
        catch (OperationCanceledException ex) when (!ct.IsCancellationRequested)
        {
            await KillAsync(process, settings, containerName);
            throw new CodeExecutorUnavailableException("Docker sandbox javob bermadi (vaqt tugadi).", ex);
        }

        var values = DockerRunnerResult.Parse(stdout);
        if (values is null)
        {
            if (process.HasExited && process.ExitCode == 137)
            {
                // Butun konteyner OOM bilan o'ldirilgan: dastur xotira limitidan oshgan.
                return new ExecutionOutcome(ExecutionOutcomeKind.MemoryLimitExceeded, null, null, null, null, request.MemoryLimitKb);
            }

            var reason = stderr.Trim();
            if (reason.Contains("Unable to find image", StringComparison.OrdinalIgnoreCase) ||
                reason.Contains("pull access denied", StringComparison.OrdinalIgnoreCase))
            {
                reason = $"'{settings.Image}' image topilmadi. Uni quring: docker build -t {settings.Image} infrastructure/runner";
            }

            logger.LogWarning("Docker sandbox natija qaytarmadi (exit {ExitCode}): {Reason}", process.ExitCode, reason);
            throw new CodeExecutorUnavailableException($"Docker sandbox ishlamadi: {reason}");
        }

        var outcome = DockerRunnerResult.Map(values, request.TimeLimitMs, request.MemoryLimitKb);
        logger.LogInformation("Docker sandbox: {Language} -> {Kind} (CPU {TimeMs} ms, {MemoryKb} KB, jami {ElapsedMs} ms)",
            request.Language, outcome.Kind, outcome.TimeMs, outcome.MemoryKb, (int)(DateTime.UtcNow - startedAt).TotalMilliseconds);
        return outcome;
    }

    /// <summary>
    /// Ishga tushishdagi tekshiruv: docker CLI va daemon ishlayaptimi, image bormi. Muammo bo'lsa tushunarli matn qaytaradi.
    /// </summary>
    public async Task<string?> CheckAsync(CancellationToken ct = default)
    {
        var settings = options.Value;
        var psi = new ProcessStartInfo(settings.DockerPath, ["image", "inspect", "--format", "{{.Id}}", settings.Image])
        {
            UseShellExecute = false,
            CreateNoWindow = true,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            StandardOutputEncoding = Utf8,
            StandardErrorEncoding = Utf8
        };

        Process? process;
        try
        {
            process = Process.Start(psi);
        }
        catch (Exception ex) when (ex is Win32Exception or InvalidOperationException)
        {
            return $"docker topilmadi ({settings.DockerPath}): {ex.Message}. Docker Desktop o'rnatilgan va PATH'da ekanini tekshiring.";
        }

        if (process is null)
        {
            return "docker ishga tushmadi.";
        }

        using (process)
        {
            using var timeout = CancellationTokenSource.CreateLinkedTokenSource(ct);
            timeout.CancelAfter(TimeSpan.FromSeconds(30));
            try
            {
                var stderrTask = process.StandardError.ReadToEndAsync(timeout.Token);
                await process.StandardOutput.ReadToEndAsync(timeout.Token);
                await process.WaitForExitAsync(timeout.Token);
                var stderr = (await stderrTask).Trim();
                if (process.ExitCode == 0)
                {
                    return null;
                }

                return stderr.Contains("No such image", StringComparison.OrdinalIgnoreCase)
                    ? $"'{settings.Image}' image topilmadi. Loyiha ildizida: docker build -t {settings.Image} infrastructure/runner"
                    : $"docker xatosi (Docker Desktop ishlayaptimi?): {stderr}";
            }
            catch (OperationCanceledException) when (!ct.IsCancellationRequested)
            {
                try { process.Kill(entireProcessTree: true); } catch (InvalidOperationException) { }
                return "docker 30 soniyada javob bermadi: Docker Desktop ishga tushganini tekshiring.";
            }
        }
    }

    private async Task KillAsync(Process process, DockerExecutorOptions settings, string containerName)
    {
        try
        {
            if (!process.HasExited)
            {
                process.Kill(entireProcessTree: true);
            }
        }
        catch (Exception ex) when (ex is InvalidOperationException or Win32Exception)
        {
            // Jarayon allaqachon tugagan.
        }

        // docker CLI to'xtatilsa ham konteyner ishlashda davom etishi mumkin: uni majburan o'chiramiz.
        try
        {
            using var rm = Process.Start(new ProcessStartInfo(settings.DockerPath, ["rm", "-f", containerName])
            {
                UseShellExecute = false,
                CreateNoWindow = true,
                RedirectStandardOutput = true,
                RedirectStandardError = true
            });
            if (rm is not null)
            {
                using var cts = new CancellationTokenSource(TimeSpan.FromSeconds(15));
                await rm.WaitForExitAsync(cts.Token);
            }
        }
        catch (Exception ex)
        {
            logger.LogWarning(ex, "Konteynerni o'chirib bo'lmadi: {Container}", containerName);
        }
    }
}
