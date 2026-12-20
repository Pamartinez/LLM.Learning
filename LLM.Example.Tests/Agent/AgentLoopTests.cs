using LLM.Example.Agent;
using LLM.Example.Configuration;
using LLM.Example.Rag;
using LLM.Example.Studio;
using LLM.Example.Tests.Support;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.Logging.Abstractions;

namespace LLM.Example.Tests.Agent;

public class AgentLoopTests
{
    private readonly TestStudio _studio = new();
    private readonly ProposalStore _store = new();
    private readonly AgentTools _tools;

    public AgentLoopTests()
    {
        var settings = new AiSettings { Provider = AiProvider.Ollama, Model = "m", EmbeddingModel = "fake-words" };
        _tools = new AgentTools(_studio.Appointments, _store, new KnowledgeBase(new WordEmbeddingGenerator(), settings, NullLogger<KnowledgeBase>.Instance));
    }

    private async Task<ChatResponse> RunAsync(params ChatResponse[] script)
    {
        var scripted = new ScriptedChatClient(script);
        using var client = new ChatClientBuilder(scripted).UseFunctionInvocation().Build();
        return await client.GetResponseAsync([new ChatMessage(ChatRole.User, "cancel APT-1")], new ChatOptions { Tools = _tools.Create() });
    }

    [Fact]
    public async Task A_model_that_tries_to_cancel_only_creates_a_proposal()
    {
        var response = await RunAsync(
            ScriptedChatClient.ToolCall("propose_cancellation", new() { ["appointmentId"] = "APT-1" }),
            ScriptedChatClient.Text("Please press Confirm."));

        Assert.Equal("Please press Confirm.", response.Text);
        Assert.Single(_tools.Proposals);
        Assert.NotNull(_studio.Appointments.FindBooked("APT-1"));
    }

    [Fact]
    public async Task Only_confirming_the_proposal_cancels()
    {
        await RunAsync(
            ScriptedChatClient.ToolCall("propose_cancellation", new() { ["appointmentId"] = "APT-1" }),
            ScriptedChatClient.Text("Please press Confirm."));
        var proposal = _tools.Proposals.Single();
        var executor = new ProposalExecutor(_studio.Appointments, _studio.Contacts);

        Assert.True(_store.TryTake(proposal.Id, out var taken));
        var confirmed = executor.Execute(taken);

        Assert.IsType<CancelResult.Cancelled>(confirmed.Cancellation);
        Assert.Null(_studio.Appointments.FindBooked("APT-1"));
        Assert.False(_store.TryTake(proposal.Id, out _));
    }

    [Fact]
    public async Task A_model_that_invents_a_tool_gets_an_error_not_a_side_effect()
    {
        var response = await RunAsync(
            ScriptedChatClient.ToolCall("cancel_appointment", new() { ["appointmentId"] = "APT-1" }),
            ScriptedChatClient.Text("Sorry."));

        Assert.Equal("Sorry.", response.Text);
        Assert.NotNull(_studio.Appointments.FindBooked("APT-1"));
    }
}
