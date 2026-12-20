using LLM.Example.Common;
using Microsoft.AspNetCore.Mvc;

namespace LLM.Example.Studio;

[ApiController]
[Route("api/[controller]")]
public class ContactsController(ContactService contactService) : ControllerBase
{
    [HttpPost]
    [ProducesResponseType<IReadOnlyList<ContactResult>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public ActionResult<IReadOnlyList<ContactResult>> Contact(ContactRequest request)
    {
        if (request.CandidateIds is not { Count: > 0 })
        {
            return this.BadRequestProblem("Pick at least one candidate.");
        }

        return contactService.Contact(request.SlotAppointmentId, request.CandidateIds) switch
        {
            ContactOutcome.Processed processed => Ok(processed.Results),
            ContactOutcome.SlotNotFreed notFreed => this.ConflictProblem(
                "No freed slot to offer.",
                $"Appointment {notFreed.AppointmentId} does not exist or is not cancelled."),
            var other => throw new InvalidOperationException($"Unhandled contact outcome {other.GetType().Name}.")
        };
    }
}
