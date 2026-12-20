using LLM.Example.Ai;
using LLM.Example.Configuration;
using Microsoft.Extensions.AI;
using System.Diagnostics;

namespace LLM.Example.Chat;

public enum ModelStatus
{
    Replied,
    EmptyReply,
    TimedOut,
    RateLimited,
    ProviderFailed
}

public class ModelResult
{
    public required ModelStatus Status { get; init; }
    public ChatReply? Reply { get; init; }
    public string? FinishReason { get; init; }
    public long ElapsedMs { get; init; }
}

public record ChatRun(string SystemPrompt, IList<AITool>? Tools = null, int MaxOutputTokens = 500, TimeSpan? Timeout = null);

public sealed class ChatModelRunner(IChatClient chatClient, AiSettings settings, ILogger<ChatModelRunner> logger)
{
    public static readonly TimeSpan Timeout = TimeSpan.FromSeconds(30);

    public Task<ModelResult> RunAsync(ChatInput input, CancellationToken ct) =>
        RunAsync(input, new ChatRun(ChatPrompts.System), ct);

    public async Task<ModelResult> RunAsync(ChatInput input, ChatRun run, CancellationToken ct)
    {
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(ct);
        timeout.CancelAfter(run.Timeout ?? Timeout);

        var messages = ChatMessageBuilder.Build(input, run.SystemPrompt);
        var options = ChatOptionsFactory.Create(settings.Provider, input.Temperature, run.Tools, run.MaxOutputTokens);

        var stopwatch = Stopwatch.StartNew();
        ChatResponse response;
        try
        {
            response = await chatClient.GetResponseAsync(messages, options, timeout.Token);
        }
        catch (OperationCanceledException) when (!ct.IsCancellationRequested)
        {
            return new ModelResult { Status = ModelStatus.TimedOut };
        }
        catch (Exception ex) when (ProviderErrors.IsRateLimited(ex))
        {
            return new ModelResult { Status = ModelStatus.RateLimited };
        }
        catch (Exception ex) when (ProviderErrors.IsProviderFailure(ex))
        {
            logger.LogError(ex, "The AI provider returned an error.");
            return new ModelResult { Status = ModelStatus.ProviderFailed };
        }

        var elapsedMs = stopwatch.ElapsedMilliseconds;
        var finishReason = response.FinishReason?.ToString();

        if (string.IsNullOrWhiteSpace(response.Text))
        {
            return new ModelResult { Status = ModelStatus.EmptyReply, FinishReason = finishReason, ElapsedMs = elapsedMs };
        }

        var reply = new ChatReply(response.Text, response.Usage?.InputTokenCount, response.Usage?.OutputTokenCount, finishReason, elapsedMs);
        return new ModelResult { Status = ModelStatus.Replied, Reply = reply, FinishReason = finishReason, ElapsedMs = elapsedMs };
    }
}
