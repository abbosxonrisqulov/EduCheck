using System.Net;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using EduCheck.Application.Interfaces.Ai;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace EduCheck.Infrastructure.ExternalServices.Ai;

/// <summary>
/// OpenAI chat completions formatidagi adapter (POST {BaseUrl}/chat/completions). Shu bitta adapter
/// OpenAI, Gemini (OpenAI-compatible) va Ollama kabi mahalliy serverlar bilan ishlaydi.
/// </summary>
public sealed class OpenAiCompatibleAssistant(
    HttpClient http,
    IOptions<AiProviderOptions> options,
    ILogger<OpenAiCompatibleAssistant> logger) : IAiAssistant
{
    private AiProviderOptions Settings => options.Value;

    public bool IsEnabled => Settings.IsConfigured;
    public string ProviderName => Settings.NormalizedProvider;
    public string ModelName => Settings.Model;

    public async Task<AiCompletion> CompleteAsync(AiPrompt prompt, CancellationToken ct = default)
    {
        var body = new JsonObject
        {
            ["model"] = Settings.Model,
            ["messages"] = new JsonArray
            {
                new JsonObject { ["role"] = "system", ["content"] = prompt.SystemMessage },
                new JsonObject { ["role"] = "user", ["content"] = prompt.UserMessage }
            },
            [Settings.EffectiveMaxTokensParameter] = prompt.MaxOutputTokens
        };
        if (Settings.Temperature is { } temperature)
        {
            body["temperature"] = temperature;
        }

        if (Settings.JsonMode)
        {
            body["response_format"] = new JsonObject { ["type"] = "json_object" };
        }

        using var request = new HttpRequestMessage(HttpMethod.Post, "chat/completions")
        {
            Content = new StringContent(body.ToJsonString(), Encoding.UTF8, "application/json")
        };
        if (!string.IsNullOrWhiteSpace(Settings.ApiKey))
        {
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", Settings.ApiKey);
        }

        HttpResponseMessage response;
        try
        {
            response = await http.SendAsync(request, ct);
        }
        catch (HttpRequestException ex)
        {
            throw new AiAssistantUnavailableException($"AI provayderga ulanib bo'lmadi: {ex.Message}", ex);
        }
        catch (TaskCanceledException ex) when (!ct.IsCancellationRequested)
        {
            throw new AiAssistantUnavailableException("AI provayder javobi kutish vaqtidan oshdi.", ex);
        }

        using (response)
        {
            var text = await response.Content.ReadAsStringAsync(ct);
            if (!response.IsSuccessStatusCode)
            {
                // Javob matnida kalit bo'lmaydi, lekin baribir qisqartirib yozamiz.
                logger.LogWarning("AI provayder xatosi {Status}: {Body}", (int)response.StatusCode, Shorten(text));
                var reason = response.StatusCode switch
                {
                    HttpStatusCode.Unauthorized or HttpStatusCode.Forbidden => "API kaliti noto'g'ri yoki ruxsat yo'q",
                    HttpStatusCode.TooManyRequests => "so'rovlar limiti oshdi",
                    _ => $"HTTP {(int)response.StatusCode}"
                };
                throw new AiAssistantUnavailableException($"AI provayder xatosi: {reason}.");
            }

            try
            {
                var json = JsonNode.Parse(text);
                var content = json?["choices"]?[0]?["message"]?["content"]?.GetValue<string>();
                if (string.IsNullOrWhiteSpace(content))
                {
                    throw new AiAssistantUnavailableException("AI provayder bo'sh javob qaytardi.");
                }

                var usage = json?["usage"];
                return new AiCompletion(content, ReadInt(usage?["prompt_tokens"]), ReadInt(usage?["completion_tokens"]));
            }
            catch (Exception ex) when (ex is JsonException or InvalidOperationException)
            {
                throw new AiAssistantUnavailableException("AI provayder javobini o'qib bo'lmadi.", ex);
            }
        }
    }

    private static int? ReadInt(JsonNode? node) =>
        node is JsonValue value && value.TryGetValue<int>(out var number) ? number : null;

    private static string Shorten(string text) => text.Length <= 500 ? text : text[..500] + "…";
}

/// <summary>AI sozlanmaganda ishlatiladi: so'rovlar qabul qilinmaydi.</summary>
public sealed class DisabledAiAssistant : IAiAssistant
{
    public bool IsEnabled => false;
    public string ProviderName => "none";
    public string ModelName => "none";

    public Task<AiCompletion> CompleteAsync(AiPrompt prompt, CancellationToken ct = default) =>
        throw new AiAssistantUnavailableException("AI yordamchi sozlanmagan.");
}
