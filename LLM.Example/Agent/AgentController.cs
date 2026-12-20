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
        if (request.Validate() is { } error)
        {
            return this.BadRequestProblem(error);
        }

        var run = new ChatRun(AgentPrompts.System, tools.Create(), MaxOutputTokens, Timeout);
        var outcome = await runner.RunAsync(request.ToInput(), run, ct);

        return this.ToResult(outcome, reply => new AgentReply(
            reply.Text, tools.Proposals, reply.InputTokens, reply.OutputTokens, reply.FinishReason, reply.ElapsedMs));
    }

    [HttpPost("proposals/{id}/confirm")]
    [ProducesResponseType<ConfirmResponse>(StatusCodes.Status200OK)]
    public ActionResult<ConfirmResponse> Confirm(string id) =>
        store.TryTake(id, out var proposal)
            ? executor.Execute(proposal)
            : this.NotFoundProblem("Proposal not found.", "It was already confirmed, rejected, or never existed.");

    [HttpPost("proposals/{id}/reject")]
    public IActionResult Reject(string id) =>
        store.TryTake(id, out _)
            ? NoContent()
            : this.NotFoundProblem("Proposal not found.", "It was already confirmed, rejected, or never existed.");
}
