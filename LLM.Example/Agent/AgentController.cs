using LLM.Example.Chat;
using LLM.Example.Common;
using Microsoft.AspNetCore.Mvc;

namespace LLM.Example.Agent;

[ApiController]
[Route("api/agent")]
public class AgentController(ChatModelRunner runner, AgentTools tools, ProposalStore store, ProposalExecutor executor) : ControllerBase
{
    private static readonly TimeSpan Timeout = TimeSpan.FromSeconds(90);
    private const int MaxOutputTokens = 1500;

    [HttpPost("chat")]
    [ProducesResponseType<AgentReply>(StatusCodes.Status200OK)]
    public async Task<ActionResult<AgentReply>> Chat(ConversationRequest request, CancellationToken ct)
    {
        var error = request.Validate();
        if (error != null)
        {
            return this.BadRequestProblem(error);
        }

        var run = new ChatRun(AgentPrompts.System, tools.Create(), MaxOutputTokens, Timeout);
        var result = await runner.RunAsync(request.ToInput(), run, ct);

        return this.ToActionResult(result, reply => new AgentReply(
            reply.Text, tools.Proposals, reply.InputTokens, reply.OutputTokens, reply.FinishReason, reply.ElapsedMs));
    }

    [HttpPost("proposals/{id}/confirm")]
    [ProducesResponseType<ConfirmResponse>(StatusCodes.Status200OK)]
    public ActionResult<ConfirmResponse> Confirm(string id)
    {
        if (!store.TryTake(id, out var proposal))
        {
            return ProposalNotFound();
        }

        return executor.Execute(proposal);
    }

    [HttpPost("proposals/{id}/reject")]
    public IActionResult Reject(string id)
    {
        if (!store.TryTake(id, out _))
        {
            return ProposalNotFound();
        }

        return NoContent();
    }

    private ObjectResult ProposalNotFound() =>
        this.NotFoundProblem("Proposal not found.", "It was already confirmed, rejected, or never existed.");
}
