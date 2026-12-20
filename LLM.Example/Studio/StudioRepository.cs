using System.Text.Json;
using System.Text.Json.Serialization;

namespace LLM.Example.Studio;

public sealed class StudioRepository
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true,
        Converters = { new JsonStringEnumConverter() }
    };

    private readonly Lock _gate = new();
    private readonly List<Appointment> _appointments;

    public IReadOnlyList<Artist> Artists { get; }
    public IReadOnlyList<Customer> Customers { get; }
    public IReadOnlyList<WaitlistEntry> Waitlist { get; }

    public StudioRepository()
    {
        var path = Path.Combine(AppContext.BaseDirectory, "Data", "seed.json");
        var seed = JsonSerializer.Deserialize<SeedData>(File.ReadAllText(path), JsonOptions)
            ?? throw new InvalidOperationException($"Seed file {path} is empty.");

        Artists = seed.Artists;
        Customers = seed.Customers;
        Waitlist = seed.Waitlist;
        _appointments = seed.Appointments;
    }

    public Appointment[] GetAppointments()
    {
        lock (_gate)
        {
            return [.. _appointments];
        }
    }

    public Appointment? FindAppointment(string id)
    {
        lock (_gate)
        {
            return _appointments.Find(a => a.Id == id);
        }
    }

    // The status check and the write must happen under one lock, or two cancels can both see Booked.
    public CancelResult Cancel(string appointmentId, Func<Appointment, FreedSlot> toSlot)
    {
        lock (_gate)
        {
            var index = _appointments.FindIndex(a => a.Id == appointmentId);
            if (index < 0)
            {
                return new CancelResult.NotFound(appointmentId);
            }

            var appointment = _appointments[index];
            if (appointment.Status == AppointmentStatus.Cancelled)
            {
                return new CancelResult.AlreadyCancelled(appointmentId);
            }
            if (appointment.Status != AppointmentStatus.Booked)
            {
                return new CancelResult.NotCancellable(appointmentId, appointment.Status);
            }

            _appointments[index] = appointment with { Status = AppointmentStatus.Cancelled };
            return new CancelResult.Cancelled(toSlot(appointment));
        }
    }

    private sealed record SeedData(
        List<Artist> Artists,
        List<Customer> Customers,
        List<Appointment> Appointments,
        List<WaitlistEntry> Waitlist);
}
