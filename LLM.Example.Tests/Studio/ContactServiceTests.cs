using LLM.Example.Studio;
using LLM.Example.Tests.Support;

namespace LLM.Example.Tests.Studio;

public class ContactServiceTests
{
    private readonly TestStudio _studio = new();

    [Fact]
    public void Contact_refuses_a_slot_that_is_not_cancelled()
    {
        var outcome = _studio.Contacts.Contact("APT-1", ["APT-3"]);

        Assert.IsType<ContactOutcome.SlotNotFreed>(outcome);
    }

    [Fact]
    public void Contact_sends_to_candidates_and_flags_the_rest()
    {
        _studio.Appointments.Cancel("APT-1");

        var processed = Assert.IsType<ContactOutcome.Processed>(_studio.Contacts.Contact("APT-1", ["APT-3", "APT-2"]));

        Assert.Equal(ContactStatus.Sent, processed.Results.Single(r => r.CandidateId == "APT-3").Status);
        Assert.Equal(ContactStatus.NotACandidate, processed.Results.Single(r => r.CandidateId == "APT-2").Status);
    }

    [Fact]
    public void Contact_never_messages_the_same_person_twice_for_one_slot()
    {
        _studio.Appointments.Cancel("APT-1");
        _studio.Contacts.Contact("APT-1", ["APT-3"]);

        var second = Assert.IsType<ContactOutcome.Processed>(_studio.Contacts.Contact("APT-1", ["APT-3"]));

        Assert.Equal(ContactStatus.AlreadyContacted, Assert.Single(second.Results).Status);
    }

    [Fact]
    public void Contact_uses_the_custom_message_when_given()
    {
        _studio.Appointments.Cancel("APT-1");
        var messages = new Dictionary<string, string> { ["APT-3"] = "Custom text" };

        var processed = Assert.IsType<ContactOutcome.Processed>(_studio.Contacts.Contact("APT-1", ["APT-3"], messages));

        Assert.Equal("Custom text", Assert.Single(processed.Results).Message);
    }

    [Fact]
    public void Contact_ignores_duplicate_ids_in_one_request()
    {
        _studio.Appointments.Cancel("APT-1");

        var processed = Assert.IsType<ContactOutcome.Processed>(_studio.Contacts.Contact("APT-1", ["APT-3", "APT-3"]));

        Assert.Single(processed.Results);
    }
}
