using System.Globalization;
using System.Text;
using EduCheck.Application.Interfaces.Execution;

namespace EduCheck.Infrastructure.ExternalServices.Docker;

/// <summary>
/// Sandbox ichidagi <c>educheck-run</c> skripti chiqishini o'qiydi va <see cref="ExecutionOutcome"/> ga aylantiradi.
/// Format: "EDUCHECK-RESULT" qatori, keyin key=value qatorlar (matnlar base64'da).
/// </summary>
public static class DockerRunnerResult
{
    public const string Marker = "EDUCHECK-RESULT";

    /// <summary>Natija qatorlarini o'qiydi. Marker bo'lmasa null (konteyner skriptgacha yetmagan).</summary>
    public static IReadOnlyDictionary<string, string>? Parse(string output)
    {
        var lines = output.Replace("\r\n", "\n").Split('\n');
        var start = Array.FindLastIndex(lines, l => l.Trim() == Marker);
        if (start < 0)
        {
            return null;
        }

        var values = new Dictionary<string, string>(StringComparer.Ordinal);
        foreach (var line in lines.Skip(start + 1))
        {
            var eq = line.IndexOf('=');
            if (eq > 0)
            {
                values[line[..eq].Trim()] = line[(eq + 1)..].Trim();
            }
        }

        return values;
    }

    /// <summary>
    /// Xom o'lchovlarni tasniflaydi. Tartib: vaqt limiti → xotira limiti → runtime xato → normal tugash
    /// (Judge0 bilan bir xil ma'no: o'lchangan vaqt CPU vaqti, xotira maksimal RSS).
    /// </summary>
    public static ExecutionOutcome Map(IReadOnlyDictionary<string, string> v, int timeLimitMs, int memoryLimitKb)
    {
        var phase = v.GetValueOrDefault("phase");
        var stdout = Text(v, "stdout");
        var stderr = Text(v, "stderr");
        var compile = Text(v, "compile");
        var exit = Int(v, "exit") ?? -1;

        switch (phase)
        {
            case "setup":
                return new ExecutionOutcome(ExecutionOutcomeKind.InternalError, null, Text(v, "error") ?? "Sandbox sozlash xatosi", null, null, null);
            case "compile":
                if (exit is 124 or 137)
                {
                    compile = ((compile ?? string.Empty) + "\nKompilyatsiya vaqt yoki xotira limitidan oshdi.").Trim();
                }

                return new ExecutionOutcome(ExecutionOutcomeKind.CompilationError, null, null, compile, null, null);
            case "run":
                break;
            default:
                return new ExecutionOutcome(ExecutionOutcomeKind.InternalError, null, "Sandbox noma'lum javob qaytardi.", null, null, null);
        }

        var cpuMs = Int(v, "cpu_ms");
        var wallMs = Int(v, "wall_ms");
        var wallLimitMs = Int(v, "wall_limit_ms") ?? timeLimitMs * 2 + 1000;
        var memoryKb = Int(v, "memory_kb");

        var kind =
            exit == 124 || cpuMs > timeLimitMs || wallMs >= wallLimitMs ? ExecutionOutcomeKind.TimeLimitExceeded
            // 137 = SIGKILL: vaqt limiti bo'lmasa, konteyner xotira limiti (OOM) sababli o'ldirilgan.
            : exit == 137 || memoryKb > memoryLimitKb ? ExecutionOutcomeKind.MemoryLimitExceeded
            : exit != 0 ? ExecutionOutcomeKind.RuntimeError
            : ExecutionOutcomeKind.Finished;

        if (kind == ExecutionOutcomeKind.RuntimeError && string.IsNullOrWhiteSpace(stderr) && exit > 128)
        {
            stderr = $"Dastur {exit - 128}-signal bilan to'xtatildi.";
        }

        var timeMs = kind == ExecutionOutcomeKind.TimeLimitExceeded ? Math.Max(cpuMs ?? 0, timeLimitMs) : cpuMs;
        var memory = kind == ExecutionOutcomeKind.MemoryLimitExceeded ? Math.Max(memoryKb ?? 0, memoryLimitKb) : memoryKb;
        return new ExecutionOutcome(kind, stdout, stderr, compile, timeMs, memory);
    }

    private static int? Int(IReadOnlyDictionary<string, string> v, string key) =>
        v.TryGetValue(key, out var s) && long.TryParse(s, NumberStyles.Integer, CultureInfo.InvariantCulture, out var n)
            ? (int)Math.Clamp(n, int.MinValue, int.MaxValue)
            : null;

    private static string? Text(IReadOnlyDictionary<string, string> v, string key)
    {
        if (!v.TryGetValue(key, out var s) || s.Length == 0)
        {
            return null;
        }

        try
        {
            return Encoding.UTF8.GetString(Convert.FromBase64String(s));
        }
        catch (FormatException)
        {
            return s;
        }
    }
}
