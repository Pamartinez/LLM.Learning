using LLM.Example.Common;
using Microsoft.AspNetCore.Mvc;

namespace LLM.Example.Studio;

[ApiController]
[Route("api/[controller]")]
public class AppointmentsController(AppointmentService appointmentService) : ControllerBase
{
    [HttpGet]
    [ProducesResponseType<IReadOnlyList<AppointmentInfo>>(StatusCodes.Status200OK)]
    public ActionResult<IReadOnlyList<AppointmentInfo>> Find([FromQuery] string customerName, [FromQuery] DateOnly? date)
    {
        if (string.IsNullOrWhiteSpace(customerName))
        {
            return this.BadRequestProblem("customerName is required.");
        }

        return Ok(appointmentService.FindAppointments(customerName, date));
    }

    [HttpPost("{id}/cancel")]
    [ProducesResponseType<CancelResult>(StatusCodes.Status200OK)]
    [ProducesResponseType<CancelResult>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<CancelResult>(StatusCodes.Status409Conflict)]
    public ActionResult<CancelResult> Cancel(string id)
    {
        var result = appointmentService.Cancel(id);

        if (result.Result == CancelOutcome.Cancelled)
        {
            return result;
        }

        if (result.Result == CancelOutcome.NotFound)
        {
            return StatusCode(StatusCodes.Status404NotFound, result);
        }

        return StatusCode(StatusCodes.Status409Conflict, result);
    }

    [HttpGet("{id}/candidates")]
    [ProducesResponseType<IReadOnlyList<Candidate>>(StatusCodes.Status200OK)]
    public ActionResult<IReadOnlyList<Candidate>> Candidates(string id) =>
        Ok(appointmentService.FindCandidates(id));
}
