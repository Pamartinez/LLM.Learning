using LLM.Example.Studio;
using LLM.Example.Tests.Support;

namespace LLM.Example.Tests.Studio;

public class AppointmentServiceTests
{
    private readonly TestStudio _studio = new();

    [Theory]
    [InlineData("Pablo Martinez")]
    [InlineData("pablo")]
    [InlineData("  MARTINEZ ")]
    public void FindAppointments_matches_partial_names_ignoring_case(string name)
    {
        var found = _studio.Appointments.FindAppointments(name, null);

        Assert.Contains(found, a => a.AppointmentId == "APT-1");
        Assert.Contains(found, a => a.AppointmentId == "APT-2");
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void FindAppointments_returns_nothing_for_a_blank_name(string name) =>
        Assert.Empty(_studio.Appointments.FindAppointments(name, null));

    [Fact]
    public void FindAppointments_filters_by_date()
    {
        var found = _studio.Appointments.FindAppointments("Pablo", new DateOnly(2027, 3, 15));

        var appointment = Assert.Single(found);
        Assert.Equal("APT-1", appointment.AppointmentId);
    }

    [Fact]
    public void FindAppointments_hides_cancelled_appointments()
    {
        _studio.Appointments.Cancel("APT-1");

        Assert.DoesNotContain(_studio.Appointments.FindAppointments("Pablo", null), a => a.AppointmentId == "APT-1");
    }

    [Fact]
    public void Cancel_reports_each_outcome()
    {
        Assert.Equal(CancelOutcome.Cancelled, _studio.Appointments.Cancel("APT-1").Result);
        Assert.Equal(CancelOutcome.AlreadyCancelled, _studio.Appointments.Cancel("APT-1").Result);
        Assert.Equal(CancelOutcome.NotFound, _studio.Appointments.Cancel("APT-999").Result);
    }

    [Fact]
    public void FindCandidates_is_empty_until_the_slot_is_cancelled() =>
        Assert.Empty(_studio.Appointments.FindCandidates("APT-1"));

    [Fact]
    public void FindCandidates_returns_same_artist_that_fit_ordered_by_waiting_time()
    {
        _studio.Appointments.Cancel("APT-1");

        var ids = _studio.Appointments.FindCandidates("APT-1").Select(c => c.CandidateId).ToList();

        Assert.Equal(["APT-3", "APT-4", "WL-1", "WL-2"], ids);
    }

    [Fact]
    public void FindCandidates_never_includes_the_cancelled_customer_or_other_artists()
    {
        _studio.Appointments.Cancel("APT-1");

        var candidates = _studio.Appointments.FindCandidates("APT-1");

        Assert.DoesNotContain(candidates, c => c.CustomerName == "Pablo Martinez");
        Assert.DoesNotContain(candidates, c => c.CandidateId == "APT-2");
    }

    [Fact]
    public void FindBooked_returns_null_once_cancelled()
    {
        Assert.NotNull(_studio.Appointments.FindBooked("APT-1"));

        _studio.Appointments.Cancel("APT-1");

        Assert.Null(_studio.Appointments.FindBooked("APT-1"));
        Assert.NotNull(_studio.Appointments.FindFreedSlot("APT-1"));
    }
}
