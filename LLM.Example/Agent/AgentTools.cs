using LLM.Example.Ai;
using LLM.Example.Rag;
using LLM.Example.Studio;
using Microsoft.Extensions.AI;
using System.ComponentModel;
using System.Globalization;

namespace LLM.Example.Agent;

public sealed class AgentTools(AppointmentService appointments, ProposalStore store, KnowledgeBase knowledge)
{
    private const int MaxMessageLength = 320;
    private const int KnowledgeResults = 3;
    private readonly List<Proposal> _proposals = [];

    public IReadOnlyList<Proposal> Proposals => _proposals;

    public IList<AITool> Create() =>
    [
        AIFunctionFactory.Create(FindAppointments, "find_appointments"),
        AIFunctionFactory.Create(ProposeCancellation, "propose_cancellation"),
        AIFunctionFactory.Create(FindCandidates, "find_candidates"),
        AIFunctionFactory.Create(ProposeContacts, "propose_contacts"),
        AIFunctionFactory.Create(SearchKnowledge, "search_knowledge")
    ];

    [Description("Find booked appointments for a customer by name (partial names work). Optionally narrow to one date.")]
    private object FindAppointments(
        [Description("Full or partial customer name.")] string customerName,
        [Description("Optional date as yyyy-MM-dd.")] string? date = null)
    {
        DateOnly? day = null;
        if (!string.IsNullOrWhiteSpace(date))
        {
            if (!DateOnly.TryParseExact(date, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var parsed))
            {
                return new { error = "date must be yyyy-MM-dd." };
            }

            day = parsed;
        }

        var matches = appointments.FindAppointments(customerName, day);
        if (matches.Count > 0 || day is null)
        {
            return matches;
        }

        return new
        {
            note = "No booking on that date. These are the customer's other bookings; ask which one, or if the year was wrong.",
            otherBookings = appointments.FindAppointments(customerName, null)
        };
    }

    [Description("Ask staff to confirm cancelling one appointment. This does NOT cancel it; staff must press Confirm.")]
    private object ProposeCancellation([Description("The appointment id, e.g. APT-1.")] string appointmentId)
    {
        var appointment = appointments.FindBooked(appointmentId);
        if (appointment is null)
        {
            return new { error = $"{appointmentId} is not a booked appointment." };
        }

        var proposal = _proposals.FirstOrDefault(p => p.Kind == ProposalKind.Cancel && p.Appointment!.AppointmentId == appointmentId);
        if (proposal is null)
        {
            proposal = Track(Proposal.ToCancel(store.NewId(), appointment));
        }

        return new { proposalId = proposal.Id, status = "AwaitingStaffConfirmation" };
    }

    [Description("List customers who could take a cancelled slot: same artist, session no longer than the slot, from later bookings and the waitlist.")]
    private object FindCandidates([Description("The id of the cancelled appointment.")] string cancelledAppointmentId)
    {
        var slot = appointments.FindFreedSlot(cancelledAppointmentId);
        var candidates = appointments.FindCandidates(cancelledAppointmentId);
        return slot is null || candidates.Count == 0
            ? new { error = $"{cancelledAppointmentId} is not a cancelled slot, or nobody fits it." }
            : new { slot, candidates };
    }

    [Description("Ask staff to confirm sending these SMS messages for a freed slot. This does NOT send anything; staff must press Confirm.")]
    private object ProposeContacts(
        [Description("The id of the cancelled appointment whose slot is offered.")] string slotAppointmentId,
        [Description("One drafted SMS per candidate, using candidate ids from find_candidates.")] IReadOnlyList<MessageDraft> messages)
    {
        if (messages is not { Count: > 0 })
        {
            return new { error = "Provide at least one message." };
        }

        var candidates = appointments.FindCandidates(slotAppointmentId).ToDictionary(c => c.CandidateId);
        var proposed = new List<ProposedMessage>();
        foreach (var draft in messages.DistinctBy(m => m.CandidateId))
        {
            if (!candidates.TryGetValue(draft.CandidateId, out var candidate))
            {
                return new { error = $"{draft.CandidateId} is not a candidate for {slotAppointmentId}." };
            }

            if (string.IsNullOrWhiteSpace(draft.Text) || draft.Text.Length > MaxMessageLength)
            {
                return new { error = $"The message for {draft.CandidateId} must have text and be at most {MaxMessageLength} characters." };
            }

            proposed.Add(new ProposedMessage(candidate.CandidateId, candidate.CustomerName, draft.Text.Trim()));
        }

        var proposal = Track(Proposal.ToContact(store.NewId(), slotAppointmentId, proposed));
        return new { proposalId = proposal.Id, status = "AwaitingStaffConfirmation", messages = proposed.Count };
    }

    [Description("Search the studio handbook: prices, deposits, cancellation policy, aftercare, age and health rules, artists, hours, waitlist. Returns the best matching passages with their source.")]
    private async Task<object> SearchKnowledge([Description("The question, in plain words.")] string query, CancellationToken ct)
    {
        try
        {
            return await knowledge.SearchAsync(query, KnowledgeResults, ct);
        }
        catch (Exception ex) when (ProviderErrors.IsRateLimited(ex) || ProviderErrors.IsProviderFailure(ex))
        {
            return new { error = "The handbook search is unavailable right now." };
        }
    }

    private Proposal Track(Proposal proposal)
    {
        store.Add(proposal);
        _proposals.Add(proposal);
        return proposal;
    }
}
