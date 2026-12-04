using System.Collections.Concurrent;
using EduCheck.Application.Interfaces.Ai;

namespace EduCheck.Tests.Auth;

/// <summary>Soxta AI: yuborilgan promptlarni saqlaydi va oldindan berilgan javobni qaytaradi.</summary>
public sealed class FakeAiAssistant : IAiAssistant
{
    public bool IsEnabled { get; set; } = true;
    public string ProviderName => "fake";
    public string ModelName => "fake-model";

    public ConcurrentQueue<AiPrompt> Prompts { get; } = new();
    public string Response { get; set; } = """{"explanation":"Kod ikkinchi sonni qo'shmayapti.","suggestions":["input().split() natijasini tekshiring","sum() dan foydalaning"]}""";
    /// <summary>Shuncha chaqiruv provayder ishlamayotgandek xato beradi.</summary>
    public int FailNext { get; set; }

    public Task<AiCompletion> CompleteAsync(AiPrompt prompt, CancellationToken ct = default)
    {
        Prompts.Enqueue(prompt);
        if (FailNext > 0)
        {
            FailNext--;
            throw new AiAssistantUnavailableException("provider down");
        }

        return Task.FromResult(new AiCompletion(Response, 100, 50));
    }
}
