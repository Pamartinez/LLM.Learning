using LLM.Example.Studio;

namespace LLM.Example.Agent;

public sealed class ProposalExecutor(AppointmentService appointments, ContactService contacts)
{
    public ConfirmResponse Execute(Proposal proposal)
    {
        if (proposal.Kind == ProposalKind.Cancel)
        {
            return Cancel(proposal);
        }

        return Contact(proposal);
    }

    private ConfirmResponse Cancel(Proposal proposal)
    {
        var id = proposal.Appointment!.AppointmentId;
        var result = appointments.Cancel(id);

        var summary = result.Result switch
        {
            CancelOutcome.Cancelled => $"Cancelled {id}. The slot is now free.",
            CancelOutcome.AlreadyCancelled => $"{id} was already cancelled.",
            CancelOutcome.NotFound => $"{id} no longer exists.",
            _ => $"{id} cannot be cancelled."
        };

        return new ConfirmResponse(summary, result, null);
    }

    private ConfirmResponse Contact(Proposal proposal)
    {
        var texts = proposal.Messages!.ToDictionary(m => m.CandidateId, m => m.Text);
        var outcome = contacts.Contact(proposal.SlotAppointmentId!, [.. texts.Keys], texts);

        if (!outcome.SlotIsFree)
        {
            return new ConfirmResponse($"{proposal.SlotAppointmentId} is not a cancelled slot, so nothing was sent.", null, []);
        }

        var sent = outcome.Results.Count(r => r.Status == ContactStatus.Sent);
        return new ConfirmResponse($"Sent {sent} of {outcome.Results.Count} message(s).", null, outcome.Results);
    }
}
