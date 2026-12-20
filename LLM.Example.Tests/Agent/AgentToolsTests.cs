using LLM.Example.Agent;
using LLM.Example.Configuration;
using LLM.Example.Rag;
using LLM.Example.Studio;
using LLM.Example.Tests.Support;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.Logging.Abstractions;

namespace LLM.Example.Tests.Agent;

public class AgentToolsTests
{
    private readonly TestStudio _studio = new();
    private readonly ProposalStore _store = new();
    private readonly AgentTools _tools;

    public AgentToolsTests()
    {
        var settings = new AiSettings { Provider = AiProvider.Ollama, Model = "m", EmbeddingModel = "fake-words" };
        var knowledge = new KnowledgeBase(new WordEmbeddingGenerator(), settings, NullLogger<KnowledgeBase>.Instance);
        _tools = new AgentTools(_studio.Appointments, _store, knowledge);
    }

    private async Task<object?> CallAsync(string tool, Dictionary<string, object?> arguments)
    {
        var function = _tools.Create().OfType<AIFunction>().Single(f => f.Name == tool);
        return await function.InvokeAsync(new AIFunctionArguments(arguments));
    }

    [Fact]
    public void The_agent_has_exactly_the_expected_tools()
    {
        var names = _tools.Create().Select(t => t.Name).Order().ToList();

        Assert.Equal(["find_appointments", "find_candidates", "propose_cancellation", "propose_contacts", "search_knowledge"], names);
    }

    [Fact]
    public async Task Proposing_a_cancellation_does_not_cancel()
    {
        await CallAsync("propose_cancellation", new() { ["appointmentId"] = "APT-1" });

        Assert.IsType<CancelProposal>(Assert.Single(_tools.Proposals));
        Assert.NotNull(_studio.Appointments.FindBooked("APT-1"));
    }

    [Fact]
    public async Task Proposing_the_same_cancellation_twice_gives_one_proposal()
    {
        await CallAsync("propose_cancellation", new() { ["appointmentId"] = "APT-1" });
        await CallAsync("propose_cancellation", new() { ["appointmentId"] = "APT-1" });

        Assert.Single(_tools.Proposals);
    }

    [Fact]
    public async Task Proposing_an_unknown_appointment_creates_nothing()
    {
        await CallAsync("propose_cancellation", new() { ["appointmentId"] = "APT-999" });

        Assert.Empty(_tools.Proposals);
    }

    [Fact]
    public async Task Contacts_cannot_be_proposed_for_a_slot_that_is_still_booked()
    {
        var drafts = new List<MessageDraft> { new("APT-3", "Hi Sofia") };

        await CallAsync("propose_contacts", new() { ["slotAppointmentId"] = "APT-1", ["messages"] = drafts });

        Assert.Empty(_tools.Proposals);
    }

    [Fact]
    public async Task Contacts_to_someone_who_is_not_a_candidate_are_refused()
    {
        _studio.Appointments.Cancel("APT-1");
        var drafts = new List<MessageDraft> { new("APT-3", "Hi Sofia"), new("APT-2", "Hi Pablo") };

        await CallAsync("propose_contacts", new() { ["slotAppointmentId"] = "APT-1", ["messages"] = drafts });

        Assert.Empty(_tools.Proposals);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public async Task Blank_messages_are_refused(string text)
    {
        _studio.Appointments.Cancel("APT-1");

        await CallAsync("propose_contacts", new() { ["slotAppointmentId"] = "APT-1", ["messages"] = new List<MessageDraft> { new("APT-3", text) } });

        Assert.Empty(_tools.Proposals);
    }

    [Fact]
    public async Task Overlong_messages_are_refused()
    {
        _studio.Appointments.Cancel("APT-1");
        var drafts = new List<MessageDraft> { new("APT-3", new string('x', 500)) };

        await CallAsync("propose_contacts", new() { ["slotAppointmentId"] = "APT-1", ["messages"] = drafts });

        Assert.Empty(_tools.Proposals);
    }

    [Fact]
    public async Task Valid_contacts_become_a_proposal_that_sends_nothing_yet()
    {
        _studio.Appointments.Cancel("APT-1");
        var drafts = new List<MessageDraft> { new("APT-3", "Hi Sofia, a slot opened.") };

        await CallAsync("propose_contacts", new() { ["slotAppointmentId"] = "APT-1", ["messages"] = drafts });

        var proposal = Assert.IsType<ContactProposal>(Assert.Single(_tools.Proposals));
        Assert.Equal("Sofia Reyes", Assert.Single(proposal.Messages).CustomerName);
        var again = Assert.IsType<ContactOutcome.Processed>(_studio.Contacts.Contact("APT-1", ["APT-3"]));
        Assert.Equal(ContactStatus.Sent, Assert.Single(again.Results).Status);
    }

    [Fact]
    public async Task A_bad_date_is_reported_to_the_model_instead_of_throwing()
    {
        var result = await CallAsync("find_appointments", new() { ["customerName"] = "Pablo", ["date"] = "15/03" });

        Assert.Contains("yyyy-MM-dd", result?.ToString());
    }

    [Fact]
    public async Task A_wrong_date_falls_back_to_the_customers_other_bookings()
    {
        var result = await CallAsync("find_appointments", new() { ["customerName"] = "Pablo", ["date"] = "2024-03-15" });

        Assert.Contains("APT-1", result?.ToString());
        Assert.Contains("APT-2", result?.ToString());
    }
}
