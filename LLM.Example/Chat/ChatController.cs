using LLM.Example.Common;
using Microsoft.AspNetCore.Mvc;

namespace LLM.Example.Chat;

[ApiController]
[Route("api/assistant")]
public class ChatController(ChatModelRunner runner) : ControllerBase
{
    [HttpPost("chat")]
    [ProducesResponseType<ChatReply>(StatusCodes.Status200OK)]
    public async Task<ActionResult<ChatReply>> Chat(ChatRequest request, CancellationToken ct)
    {
        var error = request.Validate();
        if (error != null)
        {
            return this.BadRequestProblem(error);
        }

        return this.ToActionResult(await runner.RunAsync(request.ToInput(), ct), reply => reply);
    }

    [HttpPost("conversation")]
    [ProducesResponseType<ChatReply>(StatusCodes.Status200OK)]
    public async Task<ActionResult<ChatReply>> Conversation(ConversationRequest request, CancellationToken ct)
    {
        var error = request.Validate();
        if (error != null)
        {
            return this.BadRequestProblem(error);
        }

        return this.ToActionResult(await runner.RunAsync(request.ToInput(), ct), reply => reply);
    }
}
