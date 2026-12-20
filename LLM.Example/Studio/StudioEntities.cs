using System.Text.Json.Serialization;

namespace LLM.Example.Studio;

public record Artist(string Id, string Name);

public record Customer(string Id, string Name, string Phone, string Notes);

public record Appointment(
    string Id,
    string CustomerId,
    string ArtistId,
    DateTime Start,
    int DurationMinutes,
    AppointmentStatus Status,
    DateOnly BookedOn);

public record WaitlistEntry(string Id, string CustomerId, string ArtistId, int DurationMinutes, DateOnly AddedOn);

[JsonConverter(typeof(JsonStringEnumConverter))]
public enum AppointmentStatus
{
    Booked,
    Cancelled,
    Completed
}
