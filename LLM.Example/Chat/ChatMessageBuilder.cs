using Microsoft.Extensions.AI;

namespace LLM.Example.Chat;

internal static class ChatMessageBuilder
{
    public const int MaxMessages = 40;
    public const int MaxCharacters = 2000;

    public static List<ChatMessage> Build(ChatInput input, string systemPrompt) =>
    [
        new(ChatRole.System, systemPrompt),
        .. input.Turns.TakeLast(MaxMessages).Select(ToChatMessage)
    ];

    public static string Truncate(string text) =>
        text.Length <= MaxCharacters ? text : text[..MaxCharacters];

    private static ChatMessage ToChatMessage(ChatTurn turn) =>
        new(ToChatRole(turn.Role), Truncate(turn.Content));

    private static ChatRole ToChatRole(TurnRole role) =>
        role == TurnRole.User ? ChatRole.User : ChatRole.Assistant;
}
