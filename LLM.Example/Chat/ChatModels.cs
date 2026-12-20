using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;

namespace LLM.Example.Chat;

public record ChatRequest(string Message, [Range(0d, 2d)] float? Temperature)
{
    public ChatInput ToInput() => new([new ChatTurn(TurnRole.User, Message)], Temperature);
}

public record ConversationRequest(ChatTurn[] Messages, [Range(0d, 2d)] float? Temperature)
{
    public ChatInput ToInput() => new(Messages, Temperature);
}

public record ChatTurn(TurnRole Role, string Content);

[JsonConverter(typeof(JsonStringEnumConverter))]
public enum TurnRole
{
    User,
    Assistant
}

public record ChatInput(IReadOnlyList<ChatTurn> Turns, float? Temperature);

public record ChatReply(string Text, long? InputTokens, long? OutputTokens, string? FinishReason, long ElapsedMs);
