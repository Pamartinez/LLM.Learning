namespace LLM.Example.Chat;

internal static class ChatValidation
{
    public static string? Validate(this ChatRequest request) =>
        string.IsNullOrWhiteSpace(request.Message) ? "Message is required." : null;

    public static string? Validate(this ConversationRequest request)
    {
        if (request.Messages is not { Length: > 0 })
        {
            return "Messages are required.";
        }

        if (request.Messages.Any(turn => turn is null || string.IsNullOrWhiteSpace(turn.Content)))
        {
            return "Every message needs text.";
        }

        return request.Messages[^1].Role == TurnRole.User ? null : "The last message must be from the user.";
    }
}
