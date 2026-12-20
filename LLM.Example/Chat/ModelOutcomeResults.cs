using LLM.Example.Common;
using Microsoft.AspNetCore.Mvc;

namespace LLM.Example.Chat;

public static class ModelOutcomeResults
{
    public static ActionResult<T> ToResult<T>(this ControllerBase controller, ModelOutcome outcome, Func<ChatReply, T> onReplied) => outcome switch
    {
        ModelOutcome.Replied replied => onReplied(replied.Reply),
        ModelOutcome.TimedOut => controller.GatewayTimeoutProblem("The model took too long to answer."),
        ModelOutcome.RateLimited => controller.TooManyRequestsProblem("The AI model is out of quota. Try again later."),
        ModelOutcome.ProviderFailed => controller.BadGatewayProblem("The AI model returned an error. Try again later."),
        ModelOutcome.EmptyReply empty => controller.BadGatewayProblem(
            "Empty response from model.",
            $"The model returned no text. Finish reason: {empty.FinishReason ?? "unknown"}. Elapsed: {empty.ElapsedMs} ms."),
        _ => throw new InvalidOperationException($"Unhandled model outcome {outcome.GetType().Name}.")
    };
}
