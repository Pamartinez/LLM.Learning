using LLM.Example.Chat;

namespace LLM.Example.Tests.Chat;

public class ChatValidationTests
{
    [Fact]
    public void Blank_message_is_rejected() =>
        Assert.NotNull(new ChatRequest("  ", null).Validate());

    [Fact]
    public void Empty_conversation_is_rejected() =>
        Assert.NotNull(new ConversationRequest([], null).Validate());

    [Fact]
    public void Conversation_must_end_with_a_user_turn() =>
        Assert.NotNull(new ConversationRequest([new ChatTurn(TurnRole.User, "a"), new ChatTurn(TurnRole.Assistant, "b")], null).Validate());

    [Fact]
    public void Turn_without_text_is_rejected() =>
        Assert.NotNull(new ConversationRequest([new ChatTurn(TurnRole.User, " ")], null).Validate());

    [Fact]
    public void Valid_conversation_passes() =>
        Assert.Null(new ConversationRequest([new ChatTurn(TurnRole.User, "a")], null).Validate());
}
