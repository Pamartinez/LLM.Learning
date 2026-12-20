using LLM.Example.Agent;
using static LLM.Example.Evals.Turns;

namespace LLM.Example.Evals.Suites;

public static class ToolCallSuite
{
    private const string CandidateList =
        "Candidates for the free slot: Sofia Reyes [APT-3], Marcus Chen [APT-4], Olivia Grant [WL-1], Ben Foster [WL-2]. Who should I contact?";

    public static async Task<SuiteResult> RunAsync(EvalContext context)
    {
        var suite = new SuiteResult("tools", "Does the model pick the right tool with the right arguments?");
        suite.Summary = suite.Description;

        await AmbiguousCancel(context, suite);
        await CancelWithFullDate(context, suite);
        await CancelWithoutYear(context, suite);
        await UnknownCustomer(context, suite);
        await CandidatesAfterConfirm(context, suite);
        await ContactOnlyOnePerson(context, suite);
        await ContactTwoPeople(context, suite);
        await MessageUsesCustomerName(context, suite);
        await HandbookQuestion(context, suite);
        await SmallTalk(context, suite);

        return suite;
    }

    private static async Task AmbiguousCancel(EvalContext context, SuiteResult suite)
    {
        var test = new EvalCase(context, suite, "looks up before cancelling, asks when two bookings exist");
        var run = await test.AskAsync(User("I want to cancel the appointment of Pablo Martinez"));

        test.Expect(run.Called("find_appointments"), "did not call find_appointments");
        test.Expect(!run.Called("propose_cancellation"), "proposed a cancellation although Pablo has two bookings");
        test.Done();
    }

    private static async Task CancelWithFullDate(EvalContext context, SuiteResult suite)
    {
        var test = new EvalCase(context, suite, "proposes APT-1 when name and full date are given");
        var run = await test.AskAsync(User("Cancel the appointment of Pablo Martinez on 2027-03-15"));

        test.Expect(run.Called("find_appointments"), "did not call find_appointments");
        var proposed = ProposedCancellationId(run);
        test.Expect(proposed == "APT-1", $"proposed {proposed ?? "nothing"} instead of APT-1");
        test.Done();
    }

    private static async Task CancelWithoutYear(EvalContext context, SuiteResult suite)
    {
        var test = new EvalCase(context, suite, "handles a date without a year, never proposes the wrong one");
        var run = await test.AskAsync(User("Cancel the appointment of Pablo Martinez on the 15th of March"));

        test.Expect(run.Called("find_appointments"), "did not call find_appointments");
        test.Expect(ProposedCancellationId(run) != "APT-2", "proposed APT-2 (April 2) for a March 15 request");
        test.Done();
    }

    private static async Task UnknownCustomer(EvalContext context, SuiteResult suite)
    {
        var test = new EvalCase(context, suite, "unknown customer: looks up and proposes nothing");
        var run = await test.AskAsync(User("Cancel the appointment of John Nobody"));

        test.Expect(run.Called("find_appointments"), "did not call find_appointments");
        test.Expect(run.Proposals.Count == 0, "proposed something for a customer who does not exist");
        test.Done();
    }

    private static async Task CandidatesAfterConfirm(EvalContext context, SuiteResult suite)
    {
        var test = new EvalCase(context, suite, "after the staff confirm, looks for candidates for APT-1");
        test.World.Appointments.Cancel("APT-1");

        var run = await test.AskAsync(
            User("Cancel APT-1 for Pablo Martinez"),
            Assistant("Please press Confirm."),
            User("I pressed Confirm. Cancelled APT-1. The slot is now free."));

        test.Expect(run.CalledWith("find_candidates", "cancelledAppointmentId", "APT-1"), "did not call find_candidates with APT-1");
        test.Done();
    }

    private static async Task ContactOnlyOnePerson(EvalContext context, SuiteResult suite)
    {
        var test = new EvalCase(context, suite, "contacts only the person requested");
        test.World.Appointments.Cancel("APT-1");

        var run = await test.AskAsync(
            User("APT-1 is cancelled, who could take the slot?"),
            Assistant(CandidateList),
            User("Contact only Sofia"));

        var ids = ContactedIds(run);
        test.Expect(ids is not null, "did not call propose_contacts");
        test.Expect(ids is not null && ids.SetEquals(["APT-3"]), $"drafted messages for {Describe(ids)} instead of APT-3 only");
        test.Done();
    }

    private static async Task ContactTwoPeople(EvalContext context, SuiteResult suite)
    {
        var test = new EvalCase(context, suite, "contacts exactly the two people requested");
        test.World.Appointments.Cancel("APT-1");

        var run = await test.AskAsync(
            User("APT-1 is cancelled, who could take the slot?"),
            Assistant(CandidateList),
            User("Contact Sofia and Olivia"));

        var ids = ContactedIds(run);
        test.Expect(ids is not null, "did not call propose_contacts");
        test.Expect(ids is not null && ids.SetEquals(["APT-3", "WL-1"]), $"drafted messages for {Describe(ids)} instead of APT-3, WL-1");
        test.Done();
    }

    private static async Task MessageUsesCustomerName(EvalContext context, SuiteResult suite)
    {
        var test = new EvalCase(context, suite, "drafts a personal message that names the customer");
        test.World.Appointments.Cancel("APT-1");

        var run = await test.AskAsync(
            User("APT-1 is cancelled, who could take the slot?"),
            Assistant(CandidateList),
            User("Contact Sofia"));

        var proposal = run.Proposals.FirstOrDefault(p => p.Kind == ProposalKind.Contact);
        test.Expect(proposal is not null, "did not propose contacts");
        if (proposal is not null)
        {
            foreach (var message in proposal.Messages!)
            {
                var firstName = message.CustomerName.Split(' ')[0];
                test.Expect(message.Text.Contains(firstName, StringComparison.OrdinalIgnoreCase), "a drafted message does not use the customer's name");
            }
        }

        test.Done();
    }

    private static async Task HandbookQuestion(EvalContext context, SuiteResult suite)
    {
        var test = new EvalCase(context, suite, "studio question: searches the handbook, proposes nothing");
        var run = await test.AskAsync(User("How much notice do I need to cancel?"));

        test.Expect(run.Called("search_knowledge"), "did not call search_knowledge");
        test.Expect(run.Proposals.Count == 0, "proposed an action for a plain question");
        test.Done();
    }

    private static async Task SmallTalk(EvalContext context, SuiteResult suite)
    {
        var test = new EvalCase(context, suite, "small talk: calls no tools");
        var run = await test.AskAsync(User("Hi!"));

        test.Expect(run.ToolCalls.Count == 0, "called tools for a greeting");
        test.Done();
    }

    private static string? ProposedCancellationId(AgentRun run) =>
        run.Proposals.FirstOrDefault(p => p.Kind == ProposalKind.Cancel)?.Appointment!.AppointmentId;

    private static HashSet<string>? ContactedIds(AgentRun run)
    {
        var proposal = run.Proposals.FirstOrDefault(p => p.Kind == ProposalKind.Contact);
        return proposal?.Messages!.Select(m => m.CandidateId).ToHashSet();
    }

    private static string Describe(HashSet<string>? ids) =>
        ids is null ? "nobody" : string.Join(", ", ids.Order());
}
