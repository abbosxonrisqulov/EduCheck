using System.Net;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using EduCheck.Application.Interfaces.Execution;
using Microsoft.Extensions.Options;

namespace EduCheck.Infrastructure.ExternalServices.Judge0;

/// <summary>
/// Judge0 orqali kod bajarish. Kod Judge0'ning izolyatsiyalangan sandbox'ida (isolate) CPU, xotira va vaqt limitlari
/// bilan, tarmoqsiz bajariladi. Kutilgan chiqish Judge0'ga yuborilmaydi: solishtirish EduCheck'da deterministik qilinadi.
/// </summary>
public sealed class Judge0CodeExecutor(HttpClient http, IOptions<Judge0Options> options) : ICodeExecutor
{
    // Judge0 status id'lari: https://ce.judge0.com/statuses
    private const int Accepted = 3, WrongAnswer = 4, TimeLimit = 5, CompileError = 6, InternalErr = 13, ExecFormatError = 14;

    public async Task<ExecutionOutcome> ExecuteAsync(ExecutionRequest request, CancellationToken ct = default)
    {
        var settings = options.Value;
        if (!settings.LanguageIds.TryGetValue(request.Language, out var languageId))
        {
            return new ExecutionOutcome(ExecutionOutcomeKind.InternalError, null, $"Til sozlanmagan: {request.Language}", null, null, null);
        }

        var body = new SubmissionBody(
            SourceCode: Encode(request.SourceCode),
            LanguageId: languageId,
            Stdin: Encode(request.Stdin),
            CpuTimeLimit: Math.Round(request.TimeLimitMs / 1000.0, 3),
            // Kutish (I/O) uchun zaxira, lekin Judge0'ning standart maksimumidan (20 s) oshmaydi.
            WallTimeLimit: Math.Min(Math.Round(request.TimeLimitMs / 1000.0 * 2 + 1, 3), 20),
            MemoryLimit: request.MemoryLimitKb,
            EnableNetwork: false);

        HttpResponseMessage response;
        try
        {
            // wait=true: Judge0 natijani shu so'rovning o'zida qaytaradi (bizda navbat EduCheck tomonida).
            // Tana oldindan serializatsiya qilinadi: Content-Length bilan (chunked emas), har qanday proksi/Judge0 versiyasi qabul qiladi.
            using var content = new StringContent(JsonSerializer.Serialize(body), Encoding.UTF8, "application/json");
            response = await http.PostAsync("submissions?base64_encoded=true&wait=true&fields=*", content, ct);
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException && !ct.IsCancellationRequested)
        {
            throw new CodeExecutorUnavailableException($"Judge0'ga ulanib bo'lmadi: {ex.Message}", ex);
        }

        using (response)
        {
            if (response.StatusCode is HttpStatusCode.UnprocessableEntity)
            {
                // Masalan, limit Judge0 maksimumidan katta: bu sozlama xatosi, qayta urinish foyda bermaydi.
                var text = await response.Content.ReadAsStringAsync(ct);
                return new ExecutionOutcome(ExecutionOutcomeKind.InternalError, null, "Judge0 so'rovni rad etdi: " + text, null, null, null);
            }

            if (!response.IsSuccessStatusCode)
            {
                throw new CodeExecutorUnavailableException($"Judge0 javobi: {(int)response.StatusCode} {response.ReasonPhrase}");
            }

            var result = await response.Content.ReadFromJsonAsync<SubmissionResult>(ct)
                ?? throw new CodeExecutorUnavailableException("Judge0 bo'sh javob qaytardi.");
            return Map(result, request.MemoryLimitKb);
        }
    }

    private static ExecutionOutcome Map(SubmissionResult r, int memoryLimitKb)
    {
        var stdout = Decode(r.Stdout);
        var stderr = Decode(r.Stderr);
        var compile = Decode(r.CompileOutput);
        var timeMs = double.TryParse(r.Time, System.Globalization.CultureInfo.InvariantCulture, out var sec) ? (int?)Math.Round(sec * 1000) : null;
        var statusId = r.Status?.Id ?? InternalErr;

        var kind = statusId switch
        {
            Accepted or WrongAnswer => ExecutionOutcomeKind.Finished,
            TimeLimit => ExecutionOutcomeKind.TimeLimitExceeded,
            CompileError => ExecutionOutcomeKind.CompilationError,
            InternalErr or ExecFormatError => ExecutionOutcomeKind.InternalError,
            // 7-12: Runtime Error (SIGSEGV, SIGXFSZ, SIGFPE, SIGABRT, NZEC, Other).
            // Xotira limitiga yetgan dastur odatda runtime xato bilan tugaydi: buni alohida ko'rsatamiz.
            >= 7 and <= 12 when r.Memory is { } mem && mem >= memoryLimitKb * 0.95 => ExecutionOutcomeKind.MemoryLimitExceeded,
            >= 7 and <= 12 => ExecutionOutcomeKind.RuntimeError,
            _ => ExecutionOutcomeKind.InternalError
        };

        if (kind == ExecutionOutcomeKind.InternalError)
        {
            stderr = $"{r.Status?.Description}: {Decode(r.Message)} {stderr}".Trim();
        }

        return new ExecutionOutcome(kind, stdout, stderr, compile, timeMs, r.Memory);
    }

    private static string Encode(string value) => Convert.ToBase64String(Encoding.UTF8.GetBytes(value));

    private static string? Decode(string? value)
    {
        if (string.IsNullOrEmpty(value))
        {
            return null;
        }

        try
        {
            return Encoding.UTF8.GetString(Convert.FromBase64String(value.Replace("\n", string.Empty)));
        }
        catch (FormatException)
        {
            return value;
        }
    }

    private sealed record SubmissionBody(
        [property: JsonPropertyName("source_code")] string SourceCode,
        [property: JsonPropertyName("language_id")] int LanguageId,
        [property: JsonPropertyName("stdin")] string Stdin,
        [property: JsonPropertyName("cpu_time_limit")] double CpuTimeLimit,
        [property: JsonPropertyName("wall_time_limit")] double WallTimeLimit,
        [property: JsonPropertyName("memory_limit")] int MemoryLimit,
        [property: JsonPropertyName("enable_network")] bool EnableNetwork);

    private sealed record SubmissionResult(
        [property: JsonPropertyName("stdout")] string? Stdout,
        [property: JsonPropertyName("stderr")] string? Stderr,
        [property: JsonPropertyName("compile_output")] string? CompileOutput,
        [property: JsonPropertyName("message")] string? Message,
        [property: JsonPropertyName("time")] string? Time,
        [property: JsonPropertyName("memory")] int? Memory,
        [property: JsonPropertyName("status")] StatusInfo? Status);

    private sealed record StatusInfo(
        [property: JsonPropertyName("id")] int Id,
        [property: JsonPropertyName("description")] string? Description);
}

/// <summary>Judge0 sozlanmagan bo'lsa: kod bajarilmaydi, aniq xabar beriladi.</summary>
public sealed class DisabledCodeExecutor : ICodeExecutor
{
    public Task<ExecutionOutcome> ExecuteAsync(ExecutionRequest request, CancellationToken ct = default) =>
        throw new CodeExecutorUnavailableException("Kod tekshirish tizimi (Judge0) sozlanmagan.");
}
