namespace EduCheck.Infrastructure.ExternalServices.Ai;

/// <summary>
/// AI provayder ulanishi ("Ai" bo'limi). OpenAI'ning chat completions formatidagi har qanday API qo'llab-quvvatlanadi:
/// OpenAI, Google Gemini (OpenAI-compatible endpoint), Ollama / LM Studio / vLLM kabi mahalliy serverlar.
/// API kaliti repozitoriyda saqlanmaydi: user-secrets yoki Ai__ApiKey muhit o'zgaruvchisi orqali beriladi.
/// </summary>
public sealed class AiProviderOptions
{
    public const string SectionName = "Ai";

    /// <summary>none (o'chiq), openai, gemini, ollama yoki openai-compatible.</summary>
    public string Provider { get; set; } = "none";

    /// <summary>Bo'sh bo'lsa provayder uchun standart manzil olinadi.</summary>
    public string BaseUrl { get; set; } = string.Empty;

    public string ApiKey { get; set; } = string.Empty;

    /// <summary>Masalan: gpt-4o-mini, gemini-2.5-flash, qwen2.5-coder:7b.</summary>
    public string Model { get; set; } = string.Empty;

    public int TimeoutSeconds { get; set; } = 60;

    /// <summary>Null bo'lsa yuborilmaydi (ba'zi modellar temperature'ni qabul qilmaydi).</summary>
    public double? Temperature { get; set; }

    /// <summary>Javob uzunligi parametri nomi: OpenAI uchun max_completion_tokens, boshqalar uchun max_tokens.</summary>
    public string? MaxTokensParameter { get; set; }

    /// <summary>response_format = json_object yuborilsinmi (model JSON qaytarishga majbur bo'ladi).</summary>
    public bool JsonMode { get; set; } = true;

    public string NormalizedProvider => (Provider ?? "none").Trim().ToLowerInvariant();

    public bool IsConfigured =>
        NormalizedProvider is "openai" or "gemini" or "ollama" or "openai-compatible" &&
        !string.IsNullOrWhiteSpace(Model) &&
        !string.IsNullOrWhiteSpace(EffectiveBaseUrl) &&
        (!RequiresApiKey || !string.IsNullOrWhiteSpace(ApiKey));

    public bool RequiresApiKey => NormalizedProvider is "openai" or "gemini";

    public string EffectiveBaseUrl => !string.IsNullOrWhiteSpace(BaseUrl)
        ? BaseUrl
        : NormalizedProvider switch
        {
            "openai" => "https://api.openai.com/v1/",
            "gemini" => "https://generativelanguage.googleapis.com/v1beta/openai/",
            "ollama" => "http://localhost:11434/v1/",
            _ => string.Empty
        };

    public string EffectiveMaxTokensParameter => !string.IsNullOrWhiteSpace(MaxTokensParameter)
        ? MaxTokensParameter
        : NormalizedProvider == "openai" ? "max_completion_tokens" : "max_tokens";
}

/// <summary>AI navbatini qayta ishlovchi fon xizmati sozlamalari.</summary>
public sealed class AiWorkerOptions
{
    public const string SectionName = "AiWorker";

    public bool WorkerEnabled { get; set; } = true;
    public int Concurrency { get; set; } = 1;
    public int PollIntervalMs { get; set; } = 2000;
    public int RetryDelaySeconds { get; set; } = 30;
    public int StaleAfterMinutes { get; set; } = 5;
}
