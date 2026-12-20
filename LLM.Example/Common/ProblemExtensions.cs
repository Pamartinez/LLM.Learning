using Microsoft.AspNetCore.Mvc;

namespace LLM.Example.Common;

public static class ProblemExtensions
{
    public static ObjectResult BadRequestProblem(this ControllerBase controller, string title, string? detail = null) =>
        controller.Problem(title: title, detail: detail, statusCode: StatusCodes.Status400BadRequest);

    public static ObjectResult NotFoundProblem(this ControllerBase controller, string title, string? detail = null) =>
        controller.Problem(title: title, detail: detail, statusCode: StatusCodes.Status404NotFound);

    public static ObjectResult ConflictProblem(this ControllerBase controller, string title, string? detail = null) =>
        controller.Problem(title: title, detail: detail, statusCode: StatusCodes.Status409Conflict);

    public static ObjectResult TooManyRequestsProblem(this ControllerBase controller, string title, string? detail = null) =>
        controller.Problem(title: title, detail: detail, statusCode: StatusCodes.Status429TooManyRequests);

    public static ObjectResult BadGatewayProblem(this ControllerBase controller, string title, string? detail = null) =>
        controller.Problem(title: title, detail: detail, statusCode: StatusCodes.Status502BadGateway);

    public static ObjectResult GatewayTimeoutProblem(this ControllerBase controller, string title, string? detail = null) =>
        controller.Problem(title: title, detail: detail, statusCode: StatusCodes.Status504GatewayTimeout);
}
