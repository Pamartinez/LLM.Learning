using LLM.Example.Common;
using Microsoft.AspNetCore.Mvc;

namespace LLM.Example.Chat;

public static class ModelResultExtensions
{
    public static ActionResult<T> ToActionResult<T>(this ControllerBase controller, ModelResult result, Func<ChatReply, T> onReplied)
    {
        switch (result.Status)
        {
            case ModelStatus.Replied:
                return onReplied(result.Reply!);

            case ModelStatus.TimedOut:
                return controller.GatewayTimeoutProblem("The model took too long to answer.");

            case ModelStatus.RateLimited:
                return controller.TooManyRequestsProblem("The AI model is out of quota. Try again later.");

            case ModelStatus.ProviderFailed:
                return controller.BadGatewayProblem("The AI model returned an error. Try again later.");

            default:
                return controller.BadGatewayProblem(
                    "Empty response from model.",
                    $"The model returned no text. Finish reason: {result.FinishReason ?? "unknown"}. Elapsed: {result.ElapsedMs} ms.");
        }
    }
}
