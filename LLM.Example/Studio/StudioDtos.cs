using System.Text.Json.Serialization;

namespace LLM.Example.Studio;

public record AppointmentInfo(string AppointmentId, string CustomerName, string ArtistName, DateTime Start, int DurationMinutes);

public record FreedSlot(string AppointmentId, string ArtistName, DateTime Start, int DurationMinutes);

public record Candidate(
    string CandidateId,
    string CustomerName,
    string Phone,
    string Notes,
    int DurationMinutes,
    DateOnly WaitingSince,
    CandidateType CandidateType);

[JsonConverter(typeof(JsonStringEnumConverter))]
public enum CandidateType
{
    Booking,
    Waitlist
}

public record ContactRequest(string SlotAppointmentId, IReadOnlyList<string> CandidateIds);

public record ContactResult(string CandidateId, string CustomerName, ContactStatus Status, string Message);

public record ContactOutcome(string SlotAppointmentId, bool SlotIsFree, IReadOnlyList<ContactResult> Results);

[JsonConverter(typeof(JsonStringEnumConverter))]
public enum ContactStatus
{
    Sent,
    NotACandidate,
    AlreadyContacted
}

[JsonConverter(typeof(JsonStringEnumConverter))]
public enum CancelOutcome
{
    Cancelled,
    NotFound,
    AlreadyCancelled,
    NotCancellable
}

public class CancelResult
{
    public required CancelOutcome Result { get; init; }
    public required string AppointmentId { get; init; }
    public FreedSlot? Slot { get; init; }
    public AppointmentStatus? Status { get; init; }
}
