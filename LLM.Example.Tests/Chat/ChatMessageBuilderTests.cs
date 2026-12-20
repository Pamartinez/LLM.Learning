using LLM.Example.Chat;
using Microsoft.Extensions.AI;

namespace LLM.Example.Tests.Chat;

public class ChatMessageBuilderTests
{
    [Fact]
    public void Build_puts_the_system_prompt_first()
    {
        var messages = ChatMessageBuilder.Build(new ChatInput([new ChatTurn(TurnRole.User, "hi")], null), "SYSTEM");

        Assert.Equal(ChatRole.System, messages[0].Role);
        Assert.Equal("SYSTEM", messages[0].Text);
        Assert.Equal(ChatRole.User, messages[1].Role);
    }

    [Fact]
    public void Build_keeps_only_the_latest_messages()
    {
        var turns = Enumerable.Range(0, 60).Select(i => new ChatTurn(TurnRole.User, $"m{i}")).ToList();

        var messages = ChatMessageBuilder.Build(new ChatInput(turns, null), "S");

        Assert.Equal(ChatMessageBuilder.MaxMessages + 1, messages.Count);
        Assert.Equal("m20", messages[1].Text);
        Assert.Equal("m59", messages[^1].Text);
    }

    [Fact]
    public void Truncate_cuts_long_text_and_leaves_short_text_alone()
    {
        Assert.Equal("short", ChatMessageBuilder.Truncate("short"));
        Assert.Equal(ChatMessageBuilder.MaxCharacters, ChatMessageBuilder.Truncate(new string('x', 5000)).Length);
    }

    [Fact]
    public void Build_maps_assistant_turns()
    {
        var messages = ChatMessageBuilder.Build(new ChatInput([new ChatTurn(TurnRole.Assistant, "hello")], null), "S");

        Assert.Equal(ChatRole.Assistant, messages[1].Role);
    }
}
