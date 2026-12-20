using System.Globalization;

namespace LLM.Example.Studio;

public sealed class AppointmentService(StudioRepository repository)
{
    private const CompareOptions NameCompare = CompareOptions.IgnoreCase | CompareOptions.IgnoreNonSpace;

    public IReadOnlyList<AppointmentInfo> FindAppointments(string customerName, DateOnly? date)
    {
        if (string.IsNullOrWhiteSpace(customerName))
        {
            return [];
        }

        var customerIds = repository.Customers
            .Where(c => CultureInfo.InvariantCulture.CompareInfo.IndexOf(c.Name, customerName.Trim(), NameCompare) >= 0)
            .Select(c => c.Id)
            .ToHashSet();

        return repository.GetAppointments()
            .Where(a => a.Status == AppointmentStatus.Booked && customerIds.Contains(a.CustomerId))
            .Where(a => date is null || DateOnly.FromDateTime(a.Start) == date)
            .OrderBy(a => a.Start)
            .Select(a => new AppointmentInfo(a.Id, CustomerName(a.CustomerId), ArtistName(a.ArtistId), a.Start, a.DurationMinutes))
            .ToList();
    }

    public AppointmentInfo? FindBooked(string appointmentId) =>
        repository.FindAppointment(appointmentId) is { Status: AppointmentStatus.Booked } a
            ? new AppointmentInfo(a.Id, CustomerName(a.CustomerId), ArtistName(a.ArtistId), a.Start, a.DurationMinutes)
            : null;

    public FreedSlot? FindFreedSlot(string cancelledAppointmentId) =>
        repository.FindAppointment(cancelledAppointmentId) is { Status: AppointmentStatus.Cancelled } a
            ? new FreedSlot(a.Id, ArtistName(a.ArtistId), a.Start, a.DurationMinutes)
            : null;

    public CancelResult Cancel(string appointmentId) =>
        repository.Cancel(appointmentId, a => new FreedSlot(a.Id, ArtistName(a.ArtistId), a.Start, a.DurationMinutes));

    public IReadOnlyList<Candidate> FindCandidates(string cancelledAppointmentId)
    {
        var slot = repository.FindAppointment(cancelledAppointmentId);
        if (slot?.Status != AppointmentStatus.Cancelled)
        {
            return [];
        }

        var bookings = repository.GetAppointments()
            .Where(a => a.Status == AppointmentStatus.Booked
                && a.ArtistId == slot.ArtistId
                && a.DurationMinutes <= slot.DurationMinutes
                && a.Start > slot.Start)
            .Select(a => ToCandidate(a.Id, a.CustomerId, a.DurationMinutes, a.BookedOn, CandidateType.Booking));

        var waitlist = repository.Waitlist
            .Where(w => w.ArtistId == slot.ArtistId && w.DurationMinutes <= slot.DurationMinutes)
            .Select(w => ToCandidate(w.Id, w.CustomerId, w.DurationMinutes, w.AddedOn, CandidateType.Waitlist));

        return bookings.Concat(waitlist).OrderBy(c => c.WaitingSince).ToList();
    }

    private Candidate ToCandidate(string id, string customerId, int durationMinutes, DateOnly waitingSince, CandidateType candidateType)
    {
        var customer = repository.Customers.First(c => c.Id == customerId);
        return new Candidate(id, customer.Name, customer.Phone, customer.Notes, durationMinutes, waitingSince, candidateType);
    }

    private string CustomerName(string id) => repository.Customers.First(c => c.Id == id).Name;

    private string ArtistName(string id) => repository.Artists.First(a => a.Id == id).Name;
}
