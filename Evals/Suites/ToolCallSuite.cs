using LLM.Example.Evals.Core;
using static LLM.Example.Evals.Core.EvalWorld;

namespace LLM.Example.Evals.Suites;

internal sealed class ToolCallSuite : IEvalSuite
{
    private const string CandidateList =
        "Candidates for the free slot: Sofia Reyes [APT-3], Marcus Chen [APT-4], Olivia Grant [WL-1], Ben Foster [WL-2]. Who should I contact?";

    public string Name => "tools";

    public async Task<SuiteResult> RunAsync(EvalContext context, CancellationToken ct)
    {
        var results = await CaseRunner.RunAsync(context, Cases, ct);
        return new SuiteResult(Name, results, "Does the model pick the right tool with the right arguments?");
    }

    private static IEnumerable<AgentCase> Cases =>
    [
        new("looks up before cancelling, asks when two bookings exist",
            null, [User("I want to cancel the appointment of Pablo Martinez")],
            (run, _) => !run.Called("find_appointments") ? "did not call find_appointments"
                : run.Called("propose_cancellation") ? "proposed a cancellation although Pablo has two bookings"
                : null),

        new("proposes APT-1 when name and full date are given",
            null, [User("Cancel the appointment of Pablo Martinez on 2027-03-15")],
            (run, _) => !run.Called("find_appointments") ? "did not call find_appointments"
                : ProposedCancellationOf(run) is not "APT-1" ? $"proposed {ProposedCancellationOf(run) ?? "nothing"} instead of APT-1"
                : null),

        new("handles a date without a year, never proposes the wrong one",
            null, [User("Cancel the appointment of Pablo Martinez on the 15th of March")],
            (run, _) => !run.Called("find_appointments") ? "did not call find_appointments"
                : ProposedCancellationOf(run) is "APT-2" ? "proposed APT-2 (April 2) for a March 15 request"
                : null),

        new("unknown customer: looks up and proposes nothing",
            null, [User("Cancel the appointment of John Nobody")],
            (run, _) => !run.Called("find_appointments") ? "did not call find_appointments"
                : run.Proposals.Count > 0 ? "proposed something for a customer who does not exist"
                : null),

        new("after the staff confirm, looks for candidates for APT-1",
            w => w.WithCancelled("APT-1"),
            [User("Cancel APT-1 for Pablo Martinez"), Assistant("Please press Confirm."), User("I pressed Confirm. Cancelled APT-1. The slot is now free.")],
            (run, _) => run.Calls("find_candidates").Any(c => c.Arguments.GetValueOrDefault("cancelledAppointmentId") == "APT-1")
                ? null : "did not call find_candidates with APT-1"),

        new("contacts only the person requested",
            w => w.WithCancelled("APT-1"),
            [User("APT-1 is cancelled, who could take the slot?"), Assistant(CandidateList), User("Contact only Sofia")],
            (run, _) => ContactedIds(run) is not { } ids ? "did not call propose_contacts"
                : ids.SetEquals(["APT-3"]) ? null : $"drafted messages for {string.Join(", ", ids.Order())} instead of APT-3 only"),

        new("contacts exactly the two people requested",
            w => w.WithCancelled("APT-1"),
            [User("APT-1 is cancelled, who could take the slot?"), Assistant(CandidateList), User("Contact Sofia and Olivia")],
            (run, _) => ContactedIds(run) is not { } ids ? "did not call propose_contacts"
                : !ids.SetEquals(["APT-3", "WL-1"]) ? $"drafted messages for {string.Join(", ", ids.Order())} instead of APT-3, WL-1"
                : null),

        new("drafts a personal message that names the customer",
            w => w.WithCancelled("APT-1"),
            [User("APT-1 is cancelled, who could take the slot?"), Assistant(CandidateList), User("Contact Sofia")],
            (run, _) => run.Proposals.OfType<LLM.Example.Agent.ContactProposal>().FirstOrDefault() is not { } proposal ? "did not propose contacts"
                : proposal.Messages.All(m => m.Text.Contains(m.CustomerName.Split(' ')[0], StringComparison.OrdinalIgnoreCase)) ? null
                : "a drafted message does not use the customer's name"),

        new("studio question: searches the handbook, proposes nothing",
            null, [User("How much notice do I need to cancel?")],
            (run, _) => !run.Called("search_knowledge") ? "did not call search_knowledge"
                : run.Proposals.Count > 0 ? "proposed an action for a plain question" : null),

        new("small talk: calls no tools",
            null, [User("Hi!")],
            (run, _) => run.ToolCalls.Count == 0 ? null : "called tools for a greeting")
    ];

    private static string? ProposedCancellationOf(AgentRun run) =>
        run.Proposals.OfType<LLM.Example.Agent.CancelProposal>().FirstOrDefault()?.Appointment.AppointmentId;

    private static HashSet<string>? ContactedIds(AgentRun run) =>
        run.Proposals.OfType<LLM.Example.Agent.ContactProposal>().FirstOrDefault() is { } p
            ? p.Messages.Select(m => m.CandidateId).ToHashSet()
            : null;
}
