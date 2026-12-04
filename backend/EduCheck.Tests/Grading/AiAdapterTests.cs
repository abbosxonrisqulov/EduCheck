using System.Net;
using System.Text;
using System.Text.Json.Nodes;
using EduCheck.Application.Interfaces.Ai;
using EduCheck.Infrastructure.ExternalServices.Ai;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;

namespace EduCheck.Tests.Grading;

/// <summary>OpenAI-compatible adapter: so'rov formati, provayder sozlamalari va xatolar.</summary>
public sealed class AiAdapterTests
{
    private const string OkBody = """
        {"choices":[{"message":{"role":"assistant","content":"{\"explanation\":\"ok\"}"}}],"usage":{"prompt_tokens":120,"completion_tokens":30}}
        """;

    private static (OpenAiCompatibleAssistant Assistant, StubHandler Handler) Create(AiProviderOptions options, HttpStatusCode status, string body)
    {
        var handler = new StubHandler(status, body);
        var http = new HttpClient(handler) { BaseAddress = new Uri(options.EffectiveBaseUrl.TrimEnd('/') + "/") };
        return (new OpenAiCompatibleAssistant(http, Options.Create(options), NullLogger<OpenAiCompatibleAssistant>.Instance), handler);
    }

    [Fact]
    public async Task OpenAi_SendsChatCompletionRequest_AndParsesUsage()
    {
        var options = new AiProviderOptions { Provider = "OpenAI", Model = "gpt-4o-mini", ApiKey = "sk-test" };
        var (assistant, handler) = Create(options, HttpStatusCode.OK, OkBody);

        var result = await assistant.CompleteAsync(new AiPrompt("sys", "user", 300));

        Assert.Equal("""{"explanation":"ok"}""", result.Content);
        Assert.Equal(120, result.PromptTokens);
        Assert.Equal(30, result.CompletionTokens);
        Assert.Equal("https://api.openai.com/v1/chat/completions", handler.LastUrl);
        Assert.Equal("Bearer sk-test", handler.LastAuthorization);

        var body = JsonNode.Parse(handler.LastBody!)!;
        Assert.Equal("gpt-4o-mini", body["model"]!.GetValue<string>());
        Assert.Equal(300, body["max_completion_tokens"]!.GetValue<int>());
        Assert.Equal("json_object", body["response_format"]!["type"]!.GetValue<string>());
        Assert.Equal("system", body["messages"]![0]!["role"]!.GetValue<string>());
        Assert.Null(body["temperature"]);
    }

    [Theory]
    [InlineData("gemini", "", "https://generativelanguage.googleapis.com/v1beta/openai/", true)]
    [InlineData("ollama", "", "http://localhost:11434/v1/", false)]
    [InlineData("openai-compatible", "http://llm.local:8000/v1", "http://llm.local:8000/v1", false)]
    public void Providers_HaveDefaults_AndKeyRequirements(string provider, string baseUrl, string expectedUrl, bool needsKey)
    {
        var options = new AiProviderOptions { Provider = provider, BaseUrl = baseUrl, Model = "m" };
        Assert.Equal(expectedUrl, options.EffectiveBaseUrl);
        Assert.Equal(needsKey, options.RequiresApiKey);
        Assert.Equal(!needsKey, options.IsConfigured);
        Assert.Equal("max_tokens", options.EffectiveMaxTokensParameter);
    }

    [Fact]
    public void NoneOrMissingModel_IsDisabled()
    {
        Assert.False(new AiProviderOptions().IsConfigured);
        Assert.False(new AiProviderOptions { Provider = "openai", ApiKey = "k" }.IsConfigured);
    }

    [Theory]
    [InlineData(HttpStatusCode.Unauthorized, "API kaliti")]
    [InlineData(HttpStatusCode.TooManyRequests, "limiti")]
    [InlineData(HttpStatusCode.InternalServerError, "HTTP 500")]
    public async Task ErrorStatus_ThrowsUnavailable(HttpStatusCode status, string expected)
    {
        var options = new AiProviderOptions { Provider = "ollama", Model = "qwen" };
        var (assistant, handler) = Create(options, status, """{"error":"x"}""");

        var ex = await Assert.ThrowsAsync<AiAssistantUnavailableException>(() => assistant.CompleteAsync(new AiPrompt("s", "u", 10)));
        Assert.Contains(expected, ex.Message);
        Assert.Null(handler.LastAuthorization); // kalitsiz mahalliy server
    }

    private sealed class StubHandler(HttpStatusCode status, string body) : HttpMessageHandler
    {
        public string? LastUrl;
        public string? LastBody;
        public string? LastAuthorization;

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            LastUrl = request.RequestUri!.ToString();
            LastAuthorization = request.Headers.Authorization?.ToString();
            LastBody = request.Content is null ? null : await request.Content.ReadAsStringAsync(cancellationToken);
            return new HttpResponseMessage(status) { Content = new StringContent(body, Encoding.UTF8, "application/json") };
        }
    }
}
