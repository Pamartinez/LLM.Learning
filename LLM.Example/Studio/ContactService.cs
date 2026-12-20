using System.Globalization;

namespace LLM.Example.Studio;

public sealed class ContactService(StudioRepository repository, AppointmentService appointmentService, ILogger<ContactService> logger)
{
    private readonly Lock _gate = new();
    private readonly HashSet<(string SlotId, string CandidateId)> _contacted = [];

    public ContactOutcome Contact(string slotAppointmentId, IReadOnlyList<string> candidateIds, IReadOnlyDictionary<string, string>? messages = null)
    {
        var slot = repository.FindAppointment(slotAppointmentId);
        if (slot?.Status != AppointmentStatus.Cancelled)
        {
            return new ContactOutcome(slotAppointmentId, false, []);
        }

        var artistName = repository.Artists.First(a => a.Id == slot.ArtistId).Name;
        var candidates = appointmentService.FindCandidates(slotAppointmentId).ToDictionary(c => c.CandidateId);

        var results = candidateIds
            .Distinct()
            .Select(id => candidates.TryGetValue(id, out var candidate)
                ? Send(candidate, slot, artistName, messages?.GetValueOrDefault(id))
                : new ContactResult(id, id, ContactStatus.NotACandidate, "Not a candidate for this slot, so no message was sent."))
            .ToList();

        return new ContactOutcome(slotAppointmentId, true, results);
    }

    private bool MarkContacted(string slotId, string candidateId)
    {
        lock (_gate)
        {
            return _contacted.Add((slotId, candidateId));
        }
    }

    private ContactResult Send(Candidate candidate, Appointment slot, string artistName, string? customMessage)
    {
        if (!MarkContacted(slot.Id, candidate.CandidateId))
        {
            return new ContactResult(candidate.CandidateId, candidate.CustomerName, ContactStatus.AlreadyContacted, "Already contacted for this slot, so no message was sent.");
        }

        var when = slot.Start.ToString("dddd, MMMM d 'at' h:mm tt", CultureInfo.InvariantCulture);
        var message = string.IsNullOrWhiteSpace(customMessage)
            ? $"Hi {candidate.CustomerName}, a {slot.DurationMinutes}-minute slot with {artistName} opened up on {when}. Reply YES to take it."
            : customMessage;

        // Simulated send: no SMS provider yet.
        logger.LogInformation("SMS to {Phone}: {Message}", candidate.Phone, message);

        return new ContactResult(candidate.CandidateId, candidate.CustomerName, ContactStatus.Sent, message);
    }
}
