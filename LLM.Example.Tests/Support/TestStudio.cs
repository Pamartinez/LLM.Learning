using LLM.Example.Studio;
using Microsoft.Extensions.Logging.Abstractions;

namespace LLM.Example.Tests.Support;

internal sealed class TestStudio
{
    public StudioRepository Repository { get; } = new();
    public AppointmentService Appointments { get; }
    public ContactService Contacts { get; }

    public TestStudio()
    {
        Appointments = new AppointmentService(Repository);
        Contacts = new ContactService(Repository, Appointments, NullLogger<ContactService>.Instance);
    }
}
