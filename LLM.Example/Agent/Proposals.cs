using LLM.Example.Studio;
using System.Text.Json.Serialization;

namespace LLM.Example.Agent;

[JsonPolymorphic(TypeDiscriminatorPropertyName = "kind")]
[JsonDerivedType(typeof(CancelProposal), "Cancel")]
[JsonDerivedType(typeof(ContactProposal), "Contact")]
public abstract record Proposal(string Id);

public sealed record CancelProposal(string Id, AppointmentInfo Appointment) : Proposal(Id);

public sealed record ContactProposal(string Id, string SlotAppointmentId, IReadOnlyList<ProposedMessage> Messages) : Proposal(Id);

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
