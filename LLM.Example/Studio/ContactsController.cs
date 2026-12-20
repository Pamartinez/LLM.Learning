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

        var outcome = contactService.Contact(request.SlotAppointmentId, request.CandidateIds);
        if (!outcome.SlotIsFree)
        {
            return this.ConflictProblem(
                "No freed slot to offer.",
                $"Appointment {outcome.SlotAppointmentId} does not exist or is not cancelled.");
        }

        return Ok(outcome.Results);
    }
}
