using LLM.Example.Studio;
using System.Text.Json.Serialization;

namespace LLM.Example.Agent;

[JsonConverter(typeof(JsonStringEnumConverter))]
public enum ProposalKind
{
    Cancel,
    Contact
}

public class Proposal
{
    public required string Id { get; init; }
    public required ProposalKind Kind { get; init; }
    public AppointmentInfo? Appointment { get; init; }
    public string? SlotAppointmentId { get; init; }
    public List<ProposedMessage>? Messages { get; init; }

    public static Proposal ToCancel(string id, AppointmentInfo appointment) =>
        new() { Id = id, Kind = ProposalKind.Cancel, Appointment = appointment };

    public static Proposal ToContact(string id, string slotAppointmentId, List<ProposedMessage> messages) =>
        new() { Id = id, Kind = ProposalKind.Contact, SlotAppointmentId = slotAppointmentId, Messages = messages };
}

public record ProposedMessage(string CandidateId, string CustomerName, string Text);

public record MessageDraft(string CandidateId, string Text);

public record ConfirmResponse(string Summary, CancelResult? Cancellation, IReadOnlyList<ContactResult>? Contacts);

public record AgentReply(
    string Text,
    IReadOnlyList<Proposal> Proposals,
    long? InputTokens,
    long? OutputTokens,
    string? FinishReason,
    long ElapsedMs);
