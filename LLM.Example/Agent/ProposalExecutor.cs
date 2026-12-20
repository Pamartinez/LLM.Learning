using LLM.Example.Studio;

namespace LLM.Example.Agent;

public sealed class ProposalExecutor(AppointmentService appointments, ContactService contacts)
{
    public ConfirmResponse Execute(Proposal proposal) => proposal switch
    {
        CancelProposal cancel => ExecuteCancel(cancel),
        ContactProposal contact => ExecuteContact(contact),
        _ => throw new InvalidOperationException($"Unhandled proposal {proposal.GetType().Name}.")
    };

    private ConfirmResponse ExecuteCancel(CancelProposal proposal)
    {
        var result = appointments.Cancel(proposal.Appointment.AppointmentId);
        var summary = result switch
        {
            CancelResult.Cancelled => $"Cancelled {proposal.Appointment.AppointmentId}. The slot is now free.",
            CancelResult.AlreadyCancelled => $"{proposal.Appointment.AppointmentId} was already cancelled.",
            CancelResult.NotFound => $"{proposal.Appointment.AppointmentId} no longer exists.",
            _ => $"{proposal.Appointment.AppointmentId} cannot be cancelled."
        };
        return new ConfirmResponse(summary, result, null);
    }

    private ConfirmResponse ExecuteContact(ContactProposal proposal)
    {
        var texts = proposal.Messages.ToDictionary(m => m.CandidateId, m => m.Text);
        var outcome = contacts.Contact(proposal.SlotAppointmentId, [.. texts.Keys], texts);

        return outcome switch
        {
            ContactOutcome.Processed processed => new ConfirmResponse(
                $"Sent {processed.Results.Count(r => r.Status == ContactStatus.Sent)} of {processed.Results.Count} message(s).", null, processed.Results),
            ContactOutcome.SlotNotFreed => new ConfirmResponse($"{proposal.SlotAppointmentId} is not a cancelled slot, so nothing was sent.", null, []),
            _ => throw new InvalidOperationException($"Unhandled contact outcome {outcome.GetType().Name}.")
        };
    }
}
