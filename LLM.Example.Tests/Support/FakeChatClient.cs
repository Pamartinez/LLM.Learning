using Microsoft.Extensions.AI;

namespace LLM.Example.Tests.Support;

internal sealed class FakeChatClient : IChatClient
{
    private readonly Func<CancellationToken, Task<ChatResponse>> _reply;

    public FakeChatClient(params ChatResponse[] script)
    {
        var queue = new Queue<ChatResponse>(script);
        _reply = _ => Task.FromResult(queue.Dequeue());
    }

    public FakeChatClient(Func<CancellationToken, Task<ChatResponse>> reply)
    {
        _reply = reply;
    }

    public Task<ChatResponse> GetResponseAsync(IEnumerable<ChatMessage> messages, ChatOptions? options = null, CancellationToken cancellationToken = default) =>
        _reply(cancellationToken);

    public IAsyncEnumerable<ChatResponseUpdate> GetStreamingResponseAsync(IEnumerable<ChatMessage> messages, ChatOptions? options = null, CancellationToken cancellationToken = default) =>
        throw new NotSupportedException();

    public object? GetService(Type serviceType, object? serviceKey = null) => null;

    public void Dispose()
    {
    }

    public static ChatResponse Text(string text) => new(new ChatMessage(ChatRole.Assistant, text));

    public static ChatResponse ToolCall(string name, Dictionary<string, object?> arguments)
    {
        var call = new FunctionCallContent("call-1", name, arguments);
        return new ChatResponse(new ChatMessage(ChatRole.Assistant, [call]));
    }
}
