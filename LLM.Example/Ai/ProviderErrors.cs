using System.ClientModel;

namespace LLM.Example.Ai;

public static class ProviderErrors
{
    public static bool IsRateLimited(Exception exception) =>
        GetStatusCode(exception) == StatusCodes.Status429TooManyRequests;

    public static bool IsProviderFailure(Exception exception) =>
        exception is Google.GenAI.ApiException or ClientResultException or HttpRequestException;

    public static int? GetStatusCode(Exception exception) => exception switch
    {
        Google.GenAI.ClientError error => error.StatusCode,
        Google.GenAI.ServerError error => error.StatusCode,
        ClientResultException error => error.Status,
        HttpRequestException error => (int?)error.StatusCode,
        _ => null
    };
}
