using LLM.Example.Ai;
using LLM.Example.Configuration;
using Microsoft.Extensions.AI;
using System.Diagnostics;

namespace LLM.Example.Chat;

public abstract record ModelOutcome
{
    public sealed record Replied(ChatReply Reply) : ModelOutcome;
    public sealed record EmptyReply(string? FinishReason, long ElapsedMs) : ModelOutcome;
    public sealed record TimedOut : ModelOutcome;
    public sealed record RateLimited : ModelOutcome;
    public sealed record ProviderFailed : ModelOutcome;
}

public sealed record ChatRun(string SystemPrompt, IList<AITool>? Tools = null, int MaxOutputTokens = 500, TimeSpan? Timeout = null);

public sealed class ChatModelRunner(IChatClient chatClient, AiSettings settings, ILogger<ChatModelRunner> logger)
{
    public static readonly TimeSpan Timeout = TimeSpan.FromSeconds(30);

    public Task<ModelOutcome> RunAsync(ChatInput input, CancellationToken ct) =>
        RunAsync(input, new ChatRun(ChatPrompts.System), ct);

    public async Task<ModelOutcome> RunAsync(ChatInput input, ChatRun run, CancellationToken ct)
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
            return new ModelOutcome.TimedOut();
        }
        catch (Exception ex) when (ProviderErrors.IsRateLimited(ex))
        {
            return new ModelOutcome.RateLimited();
        }
        catch (Exception ex) when (ProviderErrors.IsProviderFailure(ex))
        {
            logger.LogError(ex, "The AI provider returned an error.");
            return new ModelOutcome.ProviderFailed();
        }

        return ToOutcome(response, stopwatch.ElapsedMilliseconds);
    }

    private static ModelOutcome ToOutcome(ChatResponse response, long elapsedMs) =>
        string.IsNullOrWhiteSpace(response.Text)
            ? new ModelOutcome.EmptyReply(response.FinishReason?.ToString(), elapsedMs)
            : new ModelOutcome.Replied(new ChatReply(
                response.Text,
                response.Usage?.InputTokenCount,
                response.Usage?.OutputTokenCount,
                response.FinishReason?.ToString(),
                elapsedMs));
}
