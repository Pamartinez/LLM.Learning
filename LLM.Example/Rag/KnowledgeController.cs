using LLM.Example.Ai;
using LLM.Example.Common;
using Microsoft.AspNetCore.Mvc;

namespace LLM.Example.Rag;

[ApiController]
[Route("api/knowledge")]
public class KnowledgeController(KnowledgeBase knowledge) : ControllerBase
{
    private const int MaxTopK = 10;

    [HttpGet("search")]
    [ProducesResponseType<IReadOnlyList<KnowledgeHit>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<KnowledgeHit>>> Search(string q, int top = 3, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(q))
        {
            return this.BadRequestProblem("Query q is required.");
        }

        try
        {
            return Ok(await knowledge.SearchAsync(q, Math.Clamp(top, 1, MaxTopK), ct));
        }
        catch (Exception ex) when (ProviderErrors.IsRateLimited(ex))
        {
            return this.TooManyRequestsProblem("The embedding model is out of quota. Try again later.");
        }
        catch (Exception ex) when (ProviderErrors.IsProviderFailure(ex))
        {
            return this.BadGatewayProblem("The embedding model returned an error. Try again later.");
        }
    }
}
