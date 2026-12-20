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

public abstract record ContactOutcome
{
    public sealed record Processed(IReadOnlyList<ContactResult> Results) : ContactOutcome;
    public sealed record SlotNotFreed(string AppointmentId) : ContactOutcome;
}

[JsonConverter(typeof(JsonStringEnumConverter))]
public enum ContactStatus
{
    Sent,
    NotACandidate,
    AlreadyContacted
}

[JsonPolymorphic(TypeDiscriminatorPropertyName = "result")]
[JsonDerivedType(typeof(Cancelled), "Cancelled")]
[JsonDerivedType(typeof(NotFound), "NotFound")]
[JsonDerivedType(typeof(AlreadyCancelled), "AlreadyCancelled")]
[JsonDerivedType(typeof(NotCancellable), "NotCancellable")]
public abstract record CancelResult
{
    public sealed record Cancelled(FreedSlot Slot) : CancelResult;
    public sealed record NotFound(string AppointmentId) : CancelResult;
    public sealed record AlreadyCancelled(string AppointmentId) : CancelResult;
    public sealed record NotCancellable(string AppointmentId, AppointmentStatus Status) : CancelResult;
}
