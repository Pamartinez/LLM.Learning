using LLM.Example.Chat;
using LLM.Example.Configuration;
using LLM.Example.Tests.Support;
using Microsoft.Extensions.Logging.Abstractions;
using System.Net;

namespace LLM.Example.Tests.Chat;

public class ChatModelRunnerTests
{
    private static readonly AiSettings Settings = new() { Provider = AiProvider.Ollama, Model = "m" };
    private static readonly ChatInput Input = new([new ChatTurn(TurnRole.User, "hi")], null);

    private static ChatModelRunner RunnerFor(Microsoft.Extensions.AI.IChatClient client) =>
        new(client, Settings, NullLogger<ChatModelRunner>.Instance);

    [Fact]
    public async Task A_text_reply_becomes_Replied()
    {
        var outcome = await RunnerFor(new FakeChatClient(FakeChatClient.Text("hello"))).RunAsync(Input, CancellationToken.None);

        Assert.Equal(ModelStatus.Replied, outcome.Status);
        Assert.Equal("hello", outcome.Reply!.Text);
    }

    [Fact]
    public async Task A_blank_reply_becomes_EmptyReply()
    {
        var outcome = await RunnerFor(new FakeChatClient(FakeChatClient.Text(" "))).RunAsync(Input, CancellationToken.None);

        Assert.Equal(ModelStatus.EmptyReply, outcome.Status);
    }

    [Fact]
    public async Task Http_429_becomes_RateLimited()
    {
        var client = new FakeChatClient(_ => throw new HttpRequestException("quota", null, HttpStatusCode.TooManyRequests));

        var result = await RunnerFor(client).RunAsync(Input, CancellationToken.None);

        Assert.Equal(ModelStatus.RateLimited, result.Status);
    }

    [Fact]
    public async Task Other_http_failures_become_ProviderFailed()
    {
        var client = new FakeChatClient(_ => throw new HttpRequestException("down", null, HttpStatusCode.InternalServerError));

        var result = await RunnerFor(client).RunAsync(Input, CancellationToken.None);

        Assert.Equal(ModelStatus.ProviderFailed, result.Status);
    }

    [Fact]
    public async Task A_model_that_never_answers_becomes_TimedOut()
    {
        var client = new FakeChatClient(async ct =>
        {
            await Task.Delay(Timeout.Infinite, ct);
            return FakeChatClient.Text("never");
        });
        var run = new ChatRun("S", Timeout: TimeSpan.FromMilliseconds(100));

        var result = await RunnerFor(client).RunAsync(Input, run, CancellationToken.None);

        Assert.Equal(ModelStatus.TimedOut, result.Status);
    }

    [Fact]
    public async Task A_caller_that_gives_up_is_not_reported_as_a_timeout()
    {
        using var cts = new CancellationTokenSource();
        var client = new FakeChatClient(async ct =>
        {
            await cts.CancelAsync();
            await Task.Delay(Timeout.Infinite, ct);
            return FakeChatClient.Text("never");
        });

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => RunnerFor(client).RunAsync(Input, cts.Token));
    }
}
